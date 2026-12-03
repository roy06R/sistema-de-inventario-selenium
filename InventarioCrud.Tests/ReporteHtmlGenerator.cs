using System.Net;
using System.Text;
using OpenQA.Selenium;

namespace InventarioCrud.Tests;

public record ResultadoPrueba(
    string HistoriaUsuario,
    string CasoPrueba,
    string TipoPrueba,
    string Descripcion,
    bool Exitoso,
    string MensajeDetalle,
    string RutaCapturaRelativa,
    string CapturaBase64,
    double DuracionSegundos,
    DateTime FechaEjecucion
);

public static class ReporteHtmlGenerator
{
    private static readonly List<ResultadoPrueba> _resultados = new();
    private static readonly object _lock = new();

    public static string CarpetaReportes => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Reportes"));

    public static string CarpetaCapturas => Path.Combine(CarpetaReportes, "capturas");

    public static void Reiniciar()
    {
        lock (_lock)
        {
            _resultados.Clear();
            if (Directory.Exists(CarpetaReportes))
                Directory.Delete(CarpetaReportes, true);

            Directory.CreateDirectory(CarpetaCapturas);
        }
    }

    public static (string RutaRelativa, string Base64) TomarCaptura(IWebDriver driver, string nombreArchivo)
    {
        Directory.CreateDirectory(CarpetaCapturas);
        string limpio = string.Concat(nombreArchivo.Split(Path.GetInvalidFileNameChars())).Replace(" ", "_");
        string archivo = $"{limpio}_{DateTime.Now:HHmmss_fff}.png";
        string rutaCompleta = Path.Combine(CarpetaCapturas, archivo);

        Screenshot ss = ((ITakesScreenshot)driver).GetScreenshot();
        ss.SaveAsFile(rutaCompleta);

        return ($"capturas/{archivo}", ss.AsBase64EncodedString);
    }

    public static void RegistrarYGuardar(ResultadoPrueba resultado)
    {
        lock (_lock)
        {
            _resultados.Add(resultado);
            GenerarHtml();
        }
    }

    public static void GenerarHtml()
    {
        Directory.CreateDirectory(CarpetaReportes);
        string rutaHtml = Path.Combine(CarpetaReportes, "Reporte_Pruebas_Selenium.html");

        int total = _resultados.Count;
        int aprobadas = _resultados.Count(r => r.Exitoso);
        int fallidas = total - aprobadas;
        double duracionTotal = _resultados.Sum(r => r.DuracionSegundos);

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"es\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"UTF-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        sb.AppendLine("<title>Reporte de Pruebas Automatizadas con Selenium</title>");
        sb.AppendLine("<style>");
        sb.AppendLine(@"
            body { font-family: 'Segoe UI', system-ui, sans-serif; background: #f1f5f9; color: #0f172a; margin: 0; padding: 2rem; }
            .container { max-width: 1200px; margin: 0 auto; }
            .header { background: linear-gradient(135deg, #1e3a8a, #0f172a); color: #fff; padding: 2rem; border-radius: 12px; margin-bottom: 1.5rem; }
            .header h1 { margin: 0 0 0.5rem 0; font-size: 1.75rem; }
            .header p { margin: 0; opacity: 0.85; }
            .stats { display: grid; grid-template-columns: repeat(4, 1fr); gap: 1rem; margin-bottom: 1.5rem; }
            .stat-card { background: #fff; padding: 1.25rem; border-radius: 10px; border: 1px solid #cbd5e1; text-align: center; }
            .stat-val { font-size: 1.9rem; font-weight: 700; display: block; }
            .stat-lbl { color: #64748b; font-size: 0.85rem; font-weight: 600; text-transform: uppercase; }
            .pass { color: #16a34a; }
            .fail { color: #dc2626; }
            .card { background: #fff; border-radius: 10px; border: 1px solid #cbd5e1; padding: 1.5rem; margin-bottom: 1.25rem; box-shadow: 0 2px 6px rgba(0,0,0,0.04); }
            .card-top { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 0.5rem; border-bottom: 1px solid #e2e8f0; padding-bottom: 0.75rem; margin-bottom: 0.75rem; }
            .badges { display: flex; gap: 0.5rem; align-items: center; }
            .badge { padding: 0.25rem 0.65rem; border-radius: 999px; font-size: 0.78rem; font-weight: 700; }
            .badge-hu { background: #dbeafe; color: #1e40af; }
            .badge-tipo { background: #f3e8ff; color: #6b21a8; }
            .badge-ok { background: #dcfce7; color: #166534; }
            .badge-err { background: #fee2e2; color: #991b1b; }
            .screenshot { margin-top: 0.85rem; border: 1px solid #cbd5e1; border-radius: 8px; max-width: 100%; max-height: 440px; display: block; }
            .meta { font-size: 0.85rem; color: #475569; margin: 0.35rem 0; }
        ");
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("<div class=\"container\">");
        sb.AppendLine("<div class=\"header\">");
        sb.AppendLine("<h1>Reporte de Ejecuci&oacute;n - Pruebas Automatizadas con Selenium (C#)</h1>");
        sb.AppendLine($"<p>Sistema de Inventario CRUD &middot; Generado el {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>");
        sb.AppendLine("</div>");

        sb.AppendLine("<div class=\"stats\">");
        sb.AppendLine($"<div class=\"stat-card\"><span class=\"stat-val\">{total}</span><span class=\"stat-lbl\">Total Ejecutadas</span></div>");
        sb.AppendLine($"<div class=\"stat-card\"><span class=\"stat-val pass\">{aprobadas}</span><span class=\"stat-lbl\">Aprobadas</span></div>");
        sb.AppendLine($"<div class=\"stat-card\"><span class=\"stat-val fail\">{fallidas}</span><span class=\"stat-lbl\">Fallidas</span></div>");
        sb.AppendLine($"<div class=\"stat-card\"><span class=\"stat-val\">{duracionTotal:F2}s</span><span class=\"stat-lbl\">Duraci&oacute;n Total</span></div>");
        sb.AppendLine("</div>");

        foreach (var r in _resultados)
        {
            string estadoClase = r.Exitoso ? "badge-ok" : "badge-err";
            string estadoTexto = r.Exitoso ? "APROBADA" : "FALLIDA";
            sb.AppendLine("<div class=\"card\">");
            sb.AppendLine("<div class=\"card-top\">");
            sb.AppendLine($"<div><strong>{WebUtility.HtmlEncode(r.CasoPrueba)}</strong></div>");
            sb.AppendLine("<div class=\"badges\">");
            sb.AppendLine($"<span class=\"badge badge-hu\">{WebUtility.HtmlEncode(r.HistoriaUsuario)}</span>");
            sb.AppendLine($"<span class=\"badge badge-tipo\">{WebUtility.HtmlEncode(r.TipoPrueba)}</span>");
            sb.AppendLine($"<span class=\"badge {estadoClase}\">{estadoTexto}</span>");
            sb.AppendLine("</div></div>");
            sb.AppendLine($"<p class=\"meta\"><strong>Escenario:</strong> {WebUtility.HtmlEncode(r.Descripcion)}</p>");
            sb.AppendLine($"<p class=\"meta\"><strong>Resultado:</strong> {WebUtility.HtmlEncode(r.MensajeDetalle)} &middot; <strong>Duraci&oacute;n:</strong> {r.DuracionSegundos:F2}s &middot; <strong>Captura:</strong> {WebUtility.HtmlEncode(r.RutaCapturaRelativa)}</p>");
            if (!string.IsNullOrEmpty(r.CapturaBase64))
            {
                sb.AppendLine($"<img class=\"screenshot\" src=\"data:image/png;base64,{r.CapturaBase64}\" alt=\"{WebUtility.HtmlEncode(r.CasoPrueba)}\" />");
            }
            sb.AppendLine("</div>");
        }

        sb.AppendLine("</div></body></html>");
        File.WriteAllText(rutaHtml, sb.ToString(), new UTF8Encoding(true));
    }
}
