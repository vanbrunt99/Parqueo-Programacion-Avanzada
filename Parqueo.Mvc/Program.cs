using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Parqueo.Mvc.Infraestructura;
using Parqueo.Mvc.Servicios;
using Parqueo.Model.Contexto;

var builder = WebApplication.CreateBuilder(args);

// La identidad utiliza las tablas AspNet* del esquema personal user_13. En desarrollo
// hereda ConnectionStrings:ParqueoDb de User Secrets; la nube la recibe como secreto.
string cadenaIdentidad = builder.Configuration.GetConnectionString("ParqueoDb")
    ?? "Host=localhost;Database=parqueo;Username=parqueo;Password=placeholder";
builder.Services.AddDbContext<ParqueoIdentityContext>(opciones => opciones.UseNpgsql(cadenaIdentidad));
builder.Services.AddIdentityCore<IdentityUser>(opciones =>
    {
        opciones.User.RequireUniqueEmail = true;
        opciones.SignIn.RequireConfirmedEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ParqueoIdentityContext>()
    .AddSignInManager();

var autenticacion = builder.Services.AddAuthentication(opciones =>
    {
        opciones.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        opciones.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        opciones.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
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
        opciones.LoginPath = "/Cuenta/Ingreso";
        opciones.AccessDeniedPath = "/Cuenta/Denegado";
        opciones.SlidingExpiration = true;
    })
    .AddCookie(IdentityConstants.ExternalScheme, opciones =>
    {
        opciones.Cookie.Name = ".Parqueo.External";
        opciones.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    });

string? googleClientId = builder.Configuration["Authentication:Google:ClientId"];
string? googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    autenticacion.AddGoogle(GoogleDefaults.AuthenticationScheme, opciones =>
    {
        opciones.ClientId = googleClientId;
        opciones.ClientSecret = googleClientSecret;
        opciones.SignInScheme = IdentityConstants.ExternalScheme;
        opciones.Scope.Add("email");
        opciones.Scope.Add("profile");
        opciones.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
        opciones.ClaimActions.MapJsonKey("email_verified", "email_verified");
        opciones.ClaimActions.MapJsonKey("verified_email", "verified_email");
    });
}

var proteccionDatos = builder.Services.AddDataProtection().SetApplicationName("Parqueo-Programacion-Avanzada");
string? carpetaClaves = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(carpetaClaves))
{
    Directory.CreateDirectory(carpetaClaves);
    proteccionDatos.PersistKeysToFileSystem(new DirectoryInfo(carpetaClaves));
}
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();

// URL base del API del Trabajo 03. Es la ÚNICA configuración de datos del MVC: el MVC no se
// conecta a PostgreSQL ni lee los archivos JSON. Qué origen usan los repositorios lo decide
// el API con su propio OrigenDatos (Parqueo.Api/appsettings.json).
// Se puede cambiar sin editar el archivo: --Api:UrlBase=http://localhost:5247/ o la variable
// de entorno Api__UrlBase.
string? textoUrlApi = builder.Configuration["Api:UrlBase"];
if (!Uri.TryCreate(textoUrlApi, UriKind.Absolute, out Uri? urlApi))
{
    throw new InvalidOperationException($"Api:UrlBase debe ser una URL absoluta (valor actual: '{textoUrlApi}').");
}

// Cliente HTTP tipado (IHttpClientFactory): administra las conexiones y registra en el log
// cada llamada al API (System.Net.Http.HttpClient.ClienteApiParqueo).
builder.Services.AddHttpClient<ClienteApiParqueo>(cliente =>
{
    cliente.BaseAddress = urlApi;
    cliente.Timeout = TimeSpan.FromSeconds(30);
});

// Las vistas escriben tildes y símbolos (₡, ñ) tal cual, sin convertirlos en entidades HTML.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(opciones =>
    opciones.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddScoped<FiltroApiNoDisponible>();
builder.Services.AddSignalR();
if (!builder.Environment.IsEnvironment("Pruebas"))
{
    builder.Services.AddHostedService<PuenteActualizacionesParqueo>();
}
builder.Services.AddControllersWithViews(opciones =>
{
    // Todas las acciones POST de formularios exigen el token antiforgery.
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    opciones.Filters.AddService<FiltroApiNoDisponible>();

    // Mensajes del enlace de datos en español (por ejemplo, un año no numérico en el filtro).
    var mensajes = opciones.ModelBindingMessageProvider;
    mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
    mensajes.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número.");
    mensajes.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetMissingBindRequiredValueAccessor(campo => $"Falta el valor de {campo}.");
    mensajes.SetValueMustNotBeNullAccessor(campo => $"El campo {campo} es obligatorio.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "El valor debe ser un número.");
    mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor indicado no es válido para {campo}.");
    mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor indicado no es válido.");
});

var app = builder.Build();

// Operación explícita para preparar las tablas AspNet* en el esquema del curso durante
// despliegue; nunca ejecuta automáticamente migraciones al abrir el sitio.
if (args.Contains("--migrate-identity", StringComparer.OrdinalIgnoreCase))
{
    await using var alcanceMigracion = app.Services.CreateAsyncScope();
    var identidad = alcanceMigracion.ServiceProvider.GetRequiredService<ParqueoIdentityContext>();
    await identidad.Database.MigrateAsync();
    app.Logger.LogInformation("Migraciones de Identity aplicadas al esquema configurado.");
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Inicio/Error");
}

// Fechas, números y moneda en formato de Costa Rica.
var cultura = CultureInfo.GetCultureInfo("es-CR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = [cultura],
    SupportedUICultures = [cultura],
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Inicio}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapHub<Parqueo.Mvc.Hubs.GraficasHub>("/hubs/graficas");

app.Logger.LogInformation("Parqueo.Mvc consumirá el API en {UrlApi}", urlApi);

app.Run();
