using InventarioCrud.Web.Models;
using InventarioCrud.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ProductoService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Endpoint de autenticacion
app.MapPost("/api/login", (LoginRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Usuario) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest(new { exito = false, mensaje = "Debe completar usuario y contrasena." });

    if (req.Usuario.Trim().Length > 30 || req.Password.Trim().Length > 30)
        return Results.BadRequest(new { exito = false, mensaje = "Las credenciales exceden la longitud maxima permitida (30 caracteres)." });

    if (req.Usuario.Trim() == "admin" && req.Password == "@dmin123")
    {
        return Results.Ok(new
        {
            exito = true,
            mensaje = "Inicio de sesion exitoso.",
            usuario = "admin",
            token = "token-inventario-2026"
        });
    }

    return Results.Json(new { exito = false, mensaje = "Credenciales incorrectas. Verifique usuario y contrasena." }, statusCode: 401);
});

// Endpoints CRUD de Productos
app.MapGet("/api/productos", (ProductoService servicio, string? q) =>
{
    return Results.Ok(servicio.ObtenerTodos(q));
});

app.MapGet("/api/productos/{id:int}", (ProductoService servicio, int id) =>
{
    var prod = servicio.ObtenerPorId(id);
    return prod is null
        ? Results.NotFound(new { exito = false, mensaje = "Producto no encontrado." })
        : Results.Ok(prod);
});

app.MapPost("/api/productos", (ProductoService servicio, ProductoDto dto) =>
{
    var res = servicio.Crear(dto);
    return res.Exito
        ? Results.Created($"/api/productos/{res.Producto!.Id}", new { exito = true, mensaje = res.Mensaje, producto = res.Producto })
        : Results.BadRequest(new { exito = false, mensaje = res.Mensaje });
});

app.MapPut("/api/productos/{id:int}", (ProductoService servicio, int id, ProductoDto dto) =>
{
    var res = servicio.Actualizar(id, dto);
    if (!res.Exito && res.Mensaje == "Producto no encontrado.")
        return Results.NotFound(new { exito = false, mensaje = res.Mensaje });

    return res.Exito
        ? Results.Ok(new { exito = true, mensaje = res.Mensaje, producto = res.Producto })
        : Results.BadRequest(new { exito = false, mensaje = res.Mensaje });
});

app.MapDelete("/api/productos/{id:int}", (ProductoService servicio, int id) =>
{
    var res = servicio.Eliminar(id);
    return res.Exito
        ? Results.Ok(new { exito = true, mensaje = res.Mensaje })
        : Results.NotFound(new { exito = false, mensaje = res.Mensaje });
});

// Endpoint de reinicio para ejecucion limpia de pruebas automatizadas
app.MapPost("/api/reset", (ProductoService servicio) =>
{
    servicio.SembrarDatosIniciales();
    return Results.Ok(new { exito = true, mensaje = "Datos reiniciados correctamente." });
});

app.Run();
