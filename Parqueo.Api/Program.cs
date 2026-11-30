using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Parqueo.Api.Infraestructura;
using Parqueo.Api.Hubs;
using Parqueo.BusinessLogic;

var builder = WebApplication.CreateBuilder(args);

// La cadena de conexión vive en User Secrets (ConnectionStrings:ParqueoDb), compartidos
// con Parqueo.AppConsole. CreateBuilder los carga en el ambiente Development (el que fija
// el perfil "http" de launchSettings.json) con menor prioridad que las variables de
// entorno y la línea de comandos, que pueden sobrescribir la cadena si hace falta.

// Origen de datos de los repositorios: "Json" (predeterminado) o "BaseDatos".
// Ejemplo: dotnet run --project Parqueo.Api -- --OrigenDatos=BaseDatos
string textoOrigen = builder.Configuration["OrigenDatos"] ?? nameof(OrigenDatos.Json);
OrigenDatos origenPredeterminado = LeerOrigenDatos(textoOrigen, "OrigenDatos");
OrigenDatos origenAutomoviles = LeerOrigenDatos(
    builder.Configuration["OrigenDatosPorRepositorio:Automoviles"], "OrigenDatosPorRepositorio:Automoviles", origenPredeterminado);
OrigenDatos origenParqueos = LeerOrigenDatos(
    builder.Configuration["OrigenDatosPorRepositorio:Parqueos"], "OrigenDatosPorRepositorio:Parqueos", origenPredeterminado);
OrigenDatos origenIngresos = LeerOrigenDatos(
    builder.Configuration["OrigenDatosPorRepositorio:Ingresos"], "OrigenDatosPorRepositorio:Ingresos", origenPredeterminado);
bool usaArchivosJson = origenAutomoviles == OrigenDatos.Json
    || origenParqueos == OrigenDatos.Json
    || origenIngresos == OrigenDatos.Json;

string? cadenaConexion = builder.Configuration.GetConnectionString("ParqueoDb");
string carpetaJson = Path.GetFullPath(builder.Configuration["RutaDatosJson"] ?? "Datos", AppContext.BaseDirectory);

builder.Services.AgregarRepositoriosParqueo(
    origenAutomoviles, origenParqueos, origenIngresos, cadenaConexion, carpetaJson);
builder.Services
    .AddControllers(opciones =>
    {
        // Mensajes de enlace de datos en español (valores no numéricos, cuerpo ausente...).
        var mensajes = opciones.ModelBindingMessageProvider;
        mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
        mensajes.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número.");
        mensajes.SetMissingRequestBodyRequiredValueAccessor(() => "Falta el cuerpo JSON de la solicitud.");
        mensajes.SetValueMustNotBeNullAccessor(valor => $"El valor '{valor}' no es válido.");
    })
    .ConfigureApiBehaviorOptions(opciones =>
    {
        // Errores de validación de DTO como ProblemDetails con título en español.
        opciones.InvalidModelStateResponseFactory = contexto =>
            new BadRequestObjectResult(new ValidationProblemDetails(contexto.ModelState)
            {
                Title = "Datos inválidos",
                Status = StatusCodes.Status400BadRequest,
            })
            { ContentTypes = { "application/problem+json" } };
    });
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AddSignalR();
builder.Services.AddScoped<NotificarCambiosIngresosAttribute>();
builder.Services.AddOpenApi();

// MVC y API comparten el ticket de autenticación .Parqueo.Identity. En Azure, ambos
// procesos deben usar el mismo nombre de aplicación y montar el mismo Azure Files share.
var proteccionDatos = builder.Services
    .AddDataProtection()
    .SetApplicationName("Parqueo-Programacion-Avanzada");
string? carpetaClaves = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(carpetaClaves))
{
    Directory.CreateDirectory(carpetaClaves);
    proteccionDatos.PersistKeysToFileSystem(new DirectoryInfo(carpetaClaves));
}

builder.Services
    .AddAuthentication(opciones =>
    {
        opciones.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        opciones.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        opciones.DefaultForbidScheme = IdentityConstants.ApplicationScheme;
    })
    .AddCookie(IdentityConstants.ApplicationScheme, opciones =>
    {
        opciones.Cookie.Name = ".Parqueo.Identity";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SameSite = SameSiteMode.Lax;
        opciones.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        opciones.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();

// Cada respuesta, incluidas las de error, indica qué origen de datos la produjo
// (evidencia en Postman). Se agrega al enviar los encabezados para que el manejador de
// excepciones no la borre.
app.Use(async (contexto, siguiente) =>
{
    contexto.Response.OnStarting(() =>
    {
        contexto.Response.Headers["X-Origen-Datos"] = OrigenDeLaRuta(
            contexto.Request.Path, origenAutomoviles, origenParqueos, origenIngresos, origenPredeterminado);
        return Task.CompletedTask;
    });
    await siguiente(contexto);
});

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // documento OpenAPI en /openapi/v1.json
}

app.MapControllers();
app.MapHub<ActualizacionesIngresosHub>("/hubs/ingresos");

app.Logger.LogInformation(
    "Repositorios: Automoviles={OrigenAutomoviles}, Parqueos={OrigenParqueos}, Ingresos={OrigenIngresos}{DetalleJson}",
    origenAutomoviles,
    origenParqueos,
    origenIngresos,
    usaArchivosJson ? $" (carpeta {carpetaJson})" : string.Empty);

app.Run();

static OrigenDatos LeerOrigenDatos(string? valor, string clave, OrigenDatos predeterminado = OrigenDatos.Json)
{
    if (string.IsNullOrWhiteSpace(valor))
    {
        return predeterminado;
    }

    if (Enum.TryParse(valor, ignoreCase: true, out OrigenDatos origen) && Enum.IsDefined(origen))
    {
        return origen;
    }

    throw new InvalidOperationException($"{clave} inválido: '{valor}'. Use Json o BaseDatos.");
}

static string OrigenDeLaRuta(
    PathString ruta,
    OrigenDatos origenAutomoviles,
    OrigenDatos origenParqueos,
    OrigenDatos origenIngresos,
    OrigenDatos origenPredeterminado) =>
    ruta.StartsWithSegments("/api/automoviles") ? origenAutomoviles.ToString()
    : ruta.StartsWithSegments("/api/parqueos") ? origenParqueos.ToString()
    : ruta.StartsWithSegments("/api/ingresos") ? origenIngresos.ToString()
    : origenPredeterminado.ToString();

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
