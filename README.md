# Sistema de Inventario CRUD + Pruebas Automatizadas con Selenium (.NET 8 / C#)

Aplicación web de gestión de inventario con autenticación y operaciones CRUD completas, acompañada de una suite de pruebas automatizadas en **C# con Selenium WebDriver y xUnit** que genera un **reporte HTML con capturas de pantalla automáticas**.

## Estructura del Proyecto
- `InventarioCrud.Web/`: Aplicación web (ASP.NET Core 8 + HTML/CSS/JS + persistencia JSON).
- `InventarioCrud.Tests/`: Proyecto de pruebas automatizadas con Selenium WebDriver y xUnit.
- `Reportes/`: Carpeta generada automáticamente al ejecutar las pruebas con el reporte `Reporte_Pruebas_Selenium.html` y las capturas en `Reportes/capturas/`.

## Requisitos Previos
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Navegador **Google Chrome** o **Microsoft Edge** instalado.

## Ejecución de la Aplicación Web
```bash
dotnet run --project InventarioCrud.Web
```
- **URL:** `http://localhost:5000` (o el puerto indicado en consola)
- **Usuario:** `admin`
- **Contraseña:** `Admin123*`

## Ejecución de las Pruebas Automatizadas con Selenium
El proyecto de pruebas inicia automáticamente el servidor web en segundo plano, abre el navegador, ejecuta los 15 casos de prueba (Camino Feliz, Prueba Negativa y Prueba de Límites) y genera el reporte HTML:

```bash
dotnet test
```

Al finalizar, abre el archivo generado en:
```text
Reportes/Reporte_Pruebas_Selenium.html
```
