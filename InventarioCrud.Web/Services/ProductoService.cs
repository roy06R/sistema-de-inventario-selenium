using InventarioCrud.Web.Models;

namespace InventarioCrud.Web.Services;

public class ProductoService
{
    private readonly AlmacenamientoJson _almacenamiento = new();
    private readonly object _lock = new();
    private List<Producto> _productos;

    public ProductoService()
    {
        _productos = _almacenamiento.Cargar();
        if (_productos.Count == 0)
        {
            SembrarDatosIniciales();
        }
    }

    public void SembrarDatosIniciales()
    {
        lock (_lock)
        {
            _productos = new List<Producto>
            {
                new Producto { Id = 1, Nombre = "Laptop Dell Latitude", Categoria = "Tecnologia", Precio = 45000.00m, Stock = 10 },
                new Producto { Id = 2, Nombre = "Mouse Inalambrico Logitech", Categoria = "Accesorios", Precio = 1250.00m, Stock = 35 },
                new Producto { Id = 3, Nombre = "Monitor LG 24 Pulgadas", Categoria = "Monitores", Precio = 9800.00m, Stock = 15 }
            };
            _almacenamiento.Guardar(_productos);
        }
    }

    public List<Producto> ObtenerTodos(string? filtro = null)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(filtro))
                return _productos.ToList();

            string f = filtro.Trim().ToLowerInvariant();
            return _productos
                .Where(p => p.Nombre.ToLowerInvariant().Contains(f) || p.Categoria.ToLowerInvariant().Contains(f))
                .ToList();
        }
    }

    public Producto? ObtenerPorId(int id)
    {
        lock (_lock)
        {
            return _productos.FirstOrDefault(p => p.Id == id);
        }
    }

    public (bool Exito, string Mensaje, Producto? Producto) Crear(ProductoDto dto)
    {
        var validacion = Validar(dto);
        if (!validacion.Valido)
            return (false, validacion.Mensaje, null);

        lock (_lock)
        {
            var nuevo = new Producto
            {
                Id = _productos.Count > 0 ? _productos.Max(p => p.Id) + 1 : 1,
                Nombre = dto.Nombre.Trim(),
                Categoria = dto.Categoria.Trim(),
                Precio = dto.Precio,
                Stock = dto.Stock,
                FechaRegistro = DateTime.Now
            };
            _productos.Add(nuevo);
            _almacenamiento.Guardar(_productos);
            return (true, "Producto registrado correctamente.", nuevo);
        }
    }

    public (bool Exito, string Mensaje, Producto? Producto) Actualizar(int id, ProductoDto dto)
    {
        var validacion = Validar(dto);
        if (!validacion.Valido)
            return (false, validacion.Mensaje, null);

        lock (_lock)
        {
            var existente = _productos.FirstOrDefault(p => p.Id == id);
            if (existente == null)
                return (false, "Producto no encontrado.", null);

            existente.Nombre = dto.Nombre.Trim();
            existente.Categoria = dto.Categoria.Trim();
            existente.Precio = dto.Precio;
            existente.Stock = dto.Stock;

            _almacenamiento.Guardar(_productos);
            return (true, "Producto actualizado correctamente.", existente);
        }
    }

    public (bool Exito, string Mensaje) Eliminar(int id)
    {
        lock (_lock)
        {
            var producto = _productos.FirstOrDefault(p => p.Id == id);
            if (producto == null)
                return (false, "No se encontro un producto con ese ID.");

            _productos.Remove(producto);
            _almacenamiento.Guardar(_productos);
            return (true, "Producto eliminado correctamente.");
        }
    }

    private static (bool Valido, string Mensaje) Validar(ProductoDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre))
            return (false, "El nombre del producto es obligatorio.");
        if (dto.Nombre.Trim().Length < 2 || dto.Nombre.Trim().Length > 60)
            return (false, "El nombre debe tener entre 2 y 60 caracteres.");
        if (string.IsNullOrWhiteSpace(dto.Categoria))
            return (false, "La categoria es obligatoria.");
        if (dto.Categoria.Trim().Length > 40)
            return (false, "La categoria no puede exceder 40 caracteres.");
        if (dto.Precio <= 0 || dto.Precio > 1000000m)
            return (false, "El precio debe ser mayor a 0 y menor o igual a 1,000,000.");
        if (dto.Stock < 0 || dto.Stock > 100000)
            return (false, "El stock debe estar entre 0 y 100,000 unidades.");

        return (true, string.Empty);
    }
}
