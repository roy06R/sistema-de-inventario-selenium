namespace InventarioCrud.Web.Models;

public class Producto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}

public record LoginRequest(string Usuario, string Password);

public record ProductoDto(string Nombre, string Categoria, decimal Precio, int Stock);
