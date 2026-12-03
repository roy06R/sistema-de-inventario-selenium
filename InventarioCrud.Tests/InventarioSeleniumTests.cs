using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace InventarioCrud.Tests;

[TestCaseOrderer("InventarioCrud.Tests.OrdenAlfabeticoOrderer", "InventarioCrud.Tests")]
public class InventarioSeleniumTests : IClassFixture<SeleniumTestFixture>
{
    private readonly SeleniumTestFixture _fixture;
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;

    public InventarioSeleniumTests(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _driver = fixture.Driver;
        _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(8));
    }

    private void ReiniciarEstadoAplicacion()
    {
        using var http = new HttpClient();
        http.PostAsync($"{_fixture.BaseUrl}/api/reset", null).GetAwaiter().GetResult();

        _driver.Navigate().GoToUrl(_fixture.BaseUrl);
        ((IJavaScriptExecutor)_driver).ExecuteScript("sessionStorage.clear();");
        _driver.Navigate().Refresh();
    }

    private void IniciarSesionValida()
    {
        ReiniciarEstadoAplicacion();
        _driver.FindElement(By.Id("login-usuario")).SendKeys("admin");
        _driver.FindElement(By.Id("login-password")).SendKeys("Admin123*");
        _driver.FindElement(By.Id("btn-login")).Click();
        _wait.Until(d => !d.FindElement(By.Id("vista-dashboard")).GetAttribute("class")!.Contains("oculto"));
    }

    private void EjecutarYReportar(string hu, string caso, string tipo, string descripcion, Action accionPrueba)
    {
        var sw = Stopwatch.StartNew();
        bool exito = false;
        string mensaje = string.Empty;

        try
        {
            accionPrueba();
            exito = true;
            mensaje = "ValidaciÃ³n cumplida satisfactoriamente.";
        }
        catch (Exception ex)
        {
            exito = false;
            mensaje = $"Error: {ex.Message}";
            throw;
        }
        finally
        {
            sw.Stop();
            var (rutaRel, base64) = ReporteHtmlGenerator.TomarCaptura(_driver, caso);
            ReporteHtmlGenerator.RegistrarYGuardar(new ResultadoPrueba(
                HistoriaUsuario: hu,
                CasoPrueba: caso,
                TipoPrueba: tipo,
                Descripcion: descripcion,
                Exitoso: exito,
                MensajeDetalle: mensaje,
                RutaCapturaRelativa: rutaRel,
                CapturaBase64: base64,
                DuracionSegundos: sw.Elapsed.TotalSeconds,
                FechaEjecucion: DateTime.Now
            ));
        }
    }

    // =========================================================================
    // HU-01: Inicio de SesiÃ³n (Login)
    // =========================================================================

    [Fact]
    public void HU01_01_Login_CaminoFeliz()
    {
        EjecutarYReportar(
            "HU-01: Inicio de SesiÃ³n",
            "HU01_01_Login_CaminoFeliz",
            "Camino Feliz",
            "Ingresar credenciales vÃ¡lidas (admin / Admin123*) y acceder al panel principal.",
            () =>
            {
                ReiniciarEstadoAplicacion();
                _driver.FindElement(By.Id("login-usuario")).SendKeys("admin");
                _driver.FindElement(By.Id("login-password")).SendKeys("Admin123*");
                _driver.FindElement(By.Id("btn-login")).Click();

                _wait.Until(d => !d.FindElement(By.Id("vista-dashboard")).GetAttribute("class")!.Contains("oculto"));
                string textoUsuario = _driver.FindElement(By.Id("usuario-activo")).Text;
                Assert.Contains("admin", textoUsuario);
            });
    }

    [Fact]
    public void HU01_02_Login_PruebaNegativa()
    {
        EjecutarYReportar(
            "HU-01: Inicio de SesiÃ³n",
            "HU01_02_Login_PruebaNegativa",
            "Prueba Negativa",
            "Intentar iniciar sesiÃ³n con contraseÃ±a incorrecta y verificar mensaje de error.",
            () =>
            {
                ReiniciarEstadoAplicacion();
                _driver.FindElement(By.Id("login-usuario")).SendKeys("admin");
                _driver.FindElement(By.Id("login-password")).SendKeys("ClaveIncorrecta999");
                _driver.FindElement(By.Id("btn-login")).Click();

                var alerta = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("login-alerta"));
                    return !el.GetAttribute("class")!.Contains("oculto") ? el : null;
                });
                Assert.Contains("Credenciales incorrectas", alerta!.Text);
            });
    }

    [Fact]
    public void HU01_03_Login_PruebaLimites()
    {
        EjecutarYReportar(
            "HU-01: Inicio de SesiÃ³n",
            "HU01_03_Login_PruebaLimites",
            "Prueba de LÃ­mites",
            "Enviar campos vacÃ­os y credenciales que exceden el lÃ­mite de 30 caracteres.",
            () =>
            {
                ReiniciarEstadoAplicacion();
                // LÃ­mite inferior: campos vacÃ­os
                _driver.FindElement(By.Id("btn-login")).Click();
                var alertaVacio = _driver.FindElement(By.Id("login-alerta"));
                Assert.DoesNotContain("oculto", alertaVacio.GetAttribute("class")!);

                // LÃ­mite superior: mÃ¡s de 30 caracteres
                _driver.FindElement(By.Id("login-usuario")).SendKeys(new string('a', 35));
                _driver.FindElement(By.Id("login-password")).SendKeys(new string('b', 35));
                _driver.FindElement(By.Id("btn-login")).Click();

                var alertaLimite = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("login-alerta"));
                    return el.Text.Contains("30 caracteres") ? el : null;
                });
                Assert.NotNull(alertaLimite);
            });
    }

    // =========================================================================
    // HU-02: Registrar Producto (Create)
    // =========================================================================

    [Fact]
    public void HU02_01_CrearProducto_CaminoFeliz()
    {
        EjecutarYReportar(
            "HU-02: Registrar Producto",
            "HU02_01_CrearProducto_CaminoFeliz",
            "Camino Feliz",
            "Registrar un nuevo producto con datos vÃ¡lidos y verificar su apariciÃ³n en la tabla.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.Id("prod-nombre")).SendKeys("Teclado Mecanico Keychron");
                _driver.FindElement(By.Id("prod-categoria")).SendKeys("Perifericos");
                _driver.FindElement(By.Id("prod-precio")).SendKeys("4500");
                _driver.FindElement(By.Id("prod-stock")).SendKeys("20");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alerta = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("form-alerta"));
                    return el.Text.Contains("correctamente") ? el : null;
                });
                Assert.NotNull(alerta);
                Assert.Contains("Teclado Mecanico Keychron", _driver.FindElement(By.Id("tbody-productos")).Text);
            });
    }

    [Fact]
    public void HU02_02_CrearProducto_PruebaNegativa()
    {
        EjecutarYReportar(
            "HU-02: Registrar Producto",
            "HU02_02_CrearProducto_PruebaNegativa",
            "Prueba Negativa",
            "Intentar registrar un producto con precio negativo (-50) y verificar rechazo.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.Id("prod-nombre")).SendKeys("Producto Invalido");
                _driver.FindElement(By.Id("prod-categoria")).SendKeys("General");
                _driver.FindElement(By.Id("prod-precio")).SendKeys("-50");
                _driver.FindElement(By.Id("prod-stock")).SendKeys("5");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alerta = _driver.FindElement(By.Id("form-alerta"));
                Assert.Contains("mayor a 0", alerta.Text);
            });
    }

    [Fact]
    public void HU02_03_CrearProducto_PruebaLimites()
    {
        EjecutarYReportar(
            "HU-02: Registrar Producto",
            "HU02_03_CrearProducto_PruebaLimites",
            "Prueba de LÃ­mites",
            "Probar lÃ­mite mÃ­nimo de nombre (1 carÃ¡cter rechazado) y lÃ­mite exacto vÃ¡lido (2 caracteres y stock 0).",
            () =>
            {
                IniciarSesionValida();
                // LÃ­mite invÃ¡lido: 1 carÃ¡cter
                _driver.FindElement(By.Id("prod-nombre")).SendKeys("A");
                _driver.FindElement(By.Id("prod-categoria")).SendKeys("Test");
                _driver.FindElement(By.Id("prod-precio")).SendKeys("100");
                _driver.FindElement(By.Id("prod-stock")).SendKeys("0");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alertaError = _driver.FindElement(By.Id("form-alerta"));
                Assert.Contains("entre 2 y 60 caracteres", alertaError.Text);

                // LÃ­mite exacto vÃ¡lido: 2 caracteres y stock = 0
                var inputNombre = _driver.FindElement(By.Id("prod-nombre"));
                inputNombre.Clear();
                inputNombre.SendKeys("TV");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alertaOk = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("form-alerta"));
                    return el.Text.Contains("correctamente") ? el : null;
                });
                Assert.NotNull(alertaOk);
            });
    }

    // =========================================================================
    // HU-03: Consultar y Buscar Productos (Read)
    // =========================================================================

    [Fact]
    public void HU03_01_ListarYBuscar_CaminoFeliz()
    {
        EjecutarYReportar(
            "HU-03: Consultar Productos",
            "HU03_01_ListarYBuscar_CaminoFeliz",
            "Camino Feliz",
            "Filtrar el catÃ¡logo de productos por tÃ©rmino existente ('Laptop') y verificar resultado.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.Id("input-buscar")).SendKeys("Laptop");
                _driver.FindElement(By.Id("btn-buscar")).Click();

                _wait.Until(d => d.FindElement(By.Id("contador-productos")).Text.Contains("1 producto"));
                string tablaTexto = _driver.FindElement(By.Id("tbody-productos")).Text;
                Assert.Contains("Laptop Dell Latitude", tablaTexto);
            });
    }

    [Fact]
    public void HU03_02_ListarYBuscar_PruebaNegativa()
    {
        EjecutarYReportar(
            "HU-03: Consultar Productos",
            "HU03_02_ListarYBuscar_PruebaNegativa",
            "Prueba Negativa",
            "Buscar un producto inexistente y comprobar mensaje de tabla sin coincidencias.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.Id("input-buscar")).SendKeys("ProductoInexistenteXYZ999");
                _driver.FindElement(By.Id("btn-buscar")).Click();

                _wait.Until(d => d.FindElement(By.Id("contador-productos")).Text.Contains("0 producto"));
                string tablaTexto = _driver.FindElement(By.Id("tbody-productos")).Text;
                Assert.Contains("No se encontraron productos registrados", tablaTexto);
            });
    }

    [Fact]
    public void HU03_03_ListarYBuscar_PruebaLimites()
    {
        EjecutarYReportar(
            "HU-03: Consultar Productos",
            "HU03_03_ListarYBuscar_PruebaLimites",
            "Prueba de LÃ­mites",
            "Buscar con espacios en blanco y luego restaurar la lista completa con el botÃ³n Limpiar.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.Id("input-buscar")).SendKeys("     ");
                _driver.FindElement(By.Id("btn-buscar")).Click();
                _wait.Until(d => d.FindElement(By.Id("contador-productos")).Text.Contains("3 producto"));

                _driver.FindElement(By.Id("btn-limpiar-busqueda")).Click();
                Assert.Equal(string.Empty, _driver.FindElement(By.Id("input-buscar")).GetAttribute("value"));
            });
    }

    // =========================================================================
    // HU-04: Actualizar Producto (Update)
    // =========================================================================

    [Fact]
    public void HU04_01_ActualizarProducto_CaminoFeliz()
    {
        EjecutarYReportar(
            "HU-04: Actualizar Producto",
            "HU04_01_ActualizarProducto_CaminoFeliz",
            "Camino Feliz",
            "Editar el producto ID 1, cambiar su precio y stock, y verificar la actualizaciÃ³n.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.CssSelector("button[data-accion='editar'][data-id='1']")).Click();
                _wait.Until(d => d.FindElement(By.Id("titulo-formulario")).Text.Contains("Editar Producto #1"));

                var precio = _driver.FindElement(By.Id("prod-precio"));
                precio.Clear();
                precio.SendKeys("48500");

                var stock = _driver.FindElement(By.Id("prod-stock"));
                stock.Clear();
                stock.SendKeys("12");

                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alerta = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("form-alerta"));
                    return el.Text.Contains("actualizado correctamente") ? el : null;
                });
                Assert.NotNull(alerta);
                Assert.Contains("48500.00", _driver.FindElement(By.Id("tbody-productos")).Text);
            });
    }

    [Fact]
    public void HU04_02_ActualizarProducto_PruebaNegativa()
    {
        EjecutarYReportar(
            "HU-04: Actualizar Producto",
            "HU04_02_ActualizarProducto_PruebaNegativa",
            "Prueba Negativa",
            "Intentar guardar ediciÃ³n dejando el campo nombre vacÃ­o y verificar validaciÃ³n.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.CssSelector("button[data-accion='editar'][data-id='1']")).Click();
                _wait.Until(d => d.FindElement(By.Id("titulo-formulario")).Text.Contains("Editar Producto #1"));

                var nombre = _driver.FindElement(By.Id("prod-nombre"));
                nombre.Clear();
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alerta = _driver.FindElement(By.Id("form-alerta"));
                Assert.Contains("nombre del producto es obligatorio", alerta.Text);
            });
    }

    [Fact]
    public void HU04_03_ActualizarProducto_PruebaLimites()
    {
        EjecutarYReportar(
            "HU-04: Actualizar Producto",
            "HU04_03_ActualizarProducto_PruebaLimites",
            "Prueba de LÃ­mites",
            "Actualizar el stock al lÃ­mite superior permitido (100,000) y rechazar exceso (100,001).",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.CssSelector("button[data-accion='editar'][data-id='2']")).Click();
                _wait.Until(d => d.FindElement(By.Id("titulo-formulario")).Text.Contains("Editar Producto #2"));

                // Exceso de lÃ­mite: 100,001
                var stock = _driver.FindElement(By.Id("prod-stock"));
                stock.Clear();
                stock.SendKeys("100001");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alertaErr = _driver.FindElement(By.Id("form-alerta"));
                Assert.Contains("100,000", alertaErr.Text);

                // LÃ­mite exacto: 100,000
                stock.Clear();
                stock.SendKeys("100000");
                _driver.FindElement(By.Id("btn-guardar-producto")).Click();

                var alertaOk = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("form-alerta"));
                    return el.Text.Contains("actualizado correctamente") ? el : null;
                });
                Assert.NotNull(alertaOk);
            });
    }

    // =========================================================================
    // HU-05: Eliminar Producto (Delete)
    // =========================================================================

    [Fact]
    public void HU05_01_EliminarProducto_CaminoFeliz()
    {
        EjecutarYReportar(
            "HU-05: Eliminar Producto",
            "HU05_01_EliminarProducto_CaminoFeliz",
            "Camino Feliz",
            "Eliminar el producto ID 3 de la tabla y confirmar que desaparece del catÃ¡logo.",
            () =>
            {
                IniciarSesionValida();
                _driver.FindElement(By.CssSelector("button[data-accion='eliminar'][data-id='3']")).Click();

                var alerta = _wait.Until(d =>
                {
                    var el = d.FindElement(By.Id("tabla-alerta"));
                    return el.Text.Contains("eliminado correctamente") ? el : null;
                });
                Assert.NotNull(alerta);
                Assert.DoesNotContain("Monitor LG 24 Pulgadas", _driver.FindElement(By.Id("tbody-productos")).Text);
            });
    }

    [Fact]
    public void HU05_02_EliminarProducto_PruebaNegativa()
    {
        EjecutarYReportar(
            "HU-05: Eliminar Producto",
            "HU05_02_EliminarProducto_PruebaNegativa",
            "Prueba Negativa",
            "Intentar eliminar un producto inexistente (ID 9999) y verificar respuesta controlada.",
            () =>
            {
                IniciarSesionValida();
                var estadoHttp = ((IJavaScriptExecutor)_driver).ExecuteAsyncScript(@"
                    const callback = arguments[arguments.length - 1];
                    fetch('/api/productos/9999', { method: 'DELETE' })
                        .then(r => callback(r.status))
                        .catch(() => callback(500));
                ");
                Assert.Equal(404L, Convert.ToInt64(estadoHttp));
            });
    }

    [Fact]
    public void HU05_03_EliminarProducto_PruebaLimites()
    {
        EjecutarYReportar(
            "HU-05: Eliminar Producto",
            "HU05_03_EliminarProducto_PruebaLimites",
            "Prueba de LÃ­mites",
            "Eliminar todos los productos del inventario hasta dejar la tabla en 0 registros.",
            () =>
            {
                IniciarSesionValida();
                while (_driver.FindElements(By.CssSelector("button[data-accion='eliminar']")).Count > 0)
                {
                    _driver.FindElement(By.CssSelector("button[data-accion='eliminar']")).Click();
                    Thread.Sleep(250);
                }

                _wait.Until(d => d.FindElement(By.Id("contador-productos")).Text.Contains("0 producto"));
                Assert.Contains("No se encontraron productos registrados", _driver.FindElement(By.Id("tbody-productos")).Text);
            });
    }
}

