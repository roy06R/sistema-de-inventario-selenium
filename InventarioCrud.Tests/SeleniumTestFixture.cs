using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;

namespace InventarioCrud.Tests;

public class SeleniumTestFixture : IDisposable
{
    public IWebDriver Driver { get; }
    public string BaseUrl { get; } = "http://127.0.0.1:5099";
    private Process? _servidorWeb;

    public SeleniumTestFixture()
    {
        ReporteHtmlGenerator.Reiniciar();
        IniciarServidorWeb();
        Driver = CrearWebDriver();
    }

    private void IniciarServidorWeb()
    {
        string rutaWebCsproj = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "InventarioCrud.Web", "InventarioCrud.Web.csproj"));

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --no-build --project \"{rutaWebCsproj}\" --urls \"{BaseUrl}\"",
            UseShellExecute = false,
            CreateNoWindow = true
        };

        _servidorWeb = Process.Start(psi)
            ?? throw new InvalidOperationException("No se pudo iniciar el servidor web InventarioCrud.Web.");

        using var http = new HttpClient();
        bool listo = false;
        for (int i = 0; i < 60; i++)
        {
            try
            {
                var resp = http.GetAsync(BaseUrl).GetAwaiter().GetResult();
                if (resp.IsSuccessStatusCode)
                {
                    listo = true;
                    break;
                }
            }
            catch
            {
                Thread.Sleep(500);
            }
        }

        if (!listo)
            throw new TimeoutException($"El servidor web no respondió en {BaseUrl} tras 30 segundos.");
    }

    private static IWebDriver CrearWebDriver()
    {
        bool headless = string.Equals(Environment.GetEnvironmentVariable("HEADLESS"), "true", StringComparison.OrdinalIgnoreCase);

        try
        {
            var chromeOpts = new ChromeOptions();
            chromeOpts.AddArgument("--window-size=1366,820");
            chromeOpts.AddArgument("--disable-gpu");
            chromeOpts.AddArgument("--no-sandbox");
            if (headless) chromeOpts.AddArgument("--headless=new");

            var driver = new ChromeDriver(chromeOpts);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
            return driver;
        }
        catch (Exception exChrome)
        {
            try
            {
                var edgeOpts = new EdgeOptions();
                edgeOpts.AddArgument("--window-size=1366,820");
                if (headless) edgeOpts.AddArgument("--headless=new");

                var driver = new EdgeDriver(edgeOpts);
                driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
                return driver;
            }
            catch (Exception exEdge)
            {
                throw new InvalidOperationException(
                    $"No se pudo iniciar Chrome ni Edge.\nError Chrome: {exChrome.Message}\nError Edge: {exEdge.Message}");
            }
        }
    }

    public void Dispose()
    {
        try { Driver.Quit(); } catch { }
        try { Driver.Dispose(); } catch { }

        if (_servidorWeb != null && !_servidorWeb.HasExited)
        {
            try { _servidorWeb.Kill(entireProcessTree: true); } catch { }
            _servidorWeb.Dispose();
        }
    }
}
