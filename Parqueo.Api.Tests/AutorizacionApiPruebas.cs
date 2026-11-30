using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Parqueo.Api.Tests.Infraestructura;
using Parqueo.Model.Entidades;

namespace Parqueo.Api.Tests;

public sealed class AutorizacionApiPruebas
{
    [Fact]
    public async Task LecturasSonPublicasYEscriturasExigenAutenticacion()
    {
        using var carpeta = new CarpetaJsonTemporal();
        using var fabrica = FabricaApi.ConJson(carpeta.Ruta);
        using var anonimo = ClienteConPerfil(fabrica, "Anonimo");

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/api/automoviles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/api/ingresos/estadisticas-horarias?idParqueo=1&fecha=2026-10-01&movimiento=Entrada&tipoPrimario=sed%C3%A1n&tipoSecundario=4x4")).StatusCode);

        var respuesta = await anonimo.PostAsJsonAsync("/api/automoviles", new
        {
            color = "Azul",
            anio = 2022,
            fabricante = "Kia",
            tipo = "sedán",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task CajeroSoloPuedeRegistrarEntradasYSalidasYAdministradorPuedeMantenerCatalogos()
    {
        using var carpeta = new CarpetaJsonTemporal();
        using var fabrica = FabricaApi.ConJson(carpeta.Ruta);
        using var lector = ClienteConPerfil(fabrica, RolesParqueo.SoloLectura);
        using var cajero = ClienteConPerfil(fabrica, RolesParqueo.Cajero);
        using var administrador = ClienteConPerfil(fabrica, RolesParqueo.Administrador);

        var lectorEscribe = await lector.PostAsJsonAsync("/api/ingresos", new
        {
            idParqueo = 1,
            idAutomovil = 4,
            fechaHoraEntrada = "2026-11-29T08:00:00",
        });
        Assert.Equal(HttpStatusCode.Forbidden, lectorEscribe.StatusCode);

        var cajeroCatalogo = await cajero.PostAsJsonAsync("/api/automoviles", new
        {
            color = "Azul",
            anio = 2022,
            fabricante = "Kia",
            tipo = "sedán",
        });
        Assert.Equal(HttpStatusCode.Forbidden, cajeroCatalogo.StatusCode);

        // El PUT general solo lo puede usar Administración, incluso sobre ingresos.
        var cajeroEdicionCompleta = await cajero.PutAsJsonAsync("/api/ingresos/16", new
        {
            idParqueo = 1,
            idAutomovil = 2,
            fechaHoraEntrada = "2026-10-17T08:00:00",
            fechaHoraSalida = "2026-10-17T09:00:00",
        });
        Assert.Equal(HttpStatusCode.Forbidden, cajeroEdicionCompleta.StatusCode);

        var salida = await cajero.PutAsJsonAsync("/api/ingresos/16/salida", new
        {
            fechaHoraSalida = "2026-12-20T11:00:00",
        });
        Assert.Equal(HttpStatusCode.OK, salida.StatusCode);

        var adminCatalogo = await administrador.PostAsJsonAsync("/api/automoviles", new
        {
            color = "Azul",
            anio = 2022,
            fabricante = "Kia",
            tipo = "sedán",
        });
        Assert.Equal(HttpStatusCode.Created, adminCatalogo.StatusCode);
    }

    [Fact]
    public async Task ApiAceptaCookieIdentityProtegidoConElAnilloDeClavesCompartido()
    {
        using var carpeta = new CarpetaJsonTemporal();
        using var fabrica = FabricaApi.ConJsonConCookieCompartido(carpeta.Ruta, Path.Combine(carpeta.Ruta, "claves"));
        using var anonimo = fabrica.CreateClient();
        var sinCookie = await anonimo.PostAsJsonAsync("/api/automoviles", new
        {
            color = "Azul",
            anio = 2022,
            fabricante = "Kia",
            tipo = "sedán",
        });
        Assert.Equal(HttpStatusCode.Unauthorized, sinCookie.StatusCode);

        var proveedor = fabrica.Services.GetRequiredService<IDataProtectionProvider>();
        var protector = proveedor.CreateProtector(
            "Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationMiddleware",
            IdentityConstants.ApplicationScheme,
            "v2");
        var formato = new TicketDataFormat(protector);
        var identidad = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "usuario-prueba"),
                new Claim(ClaimTypes.Name, "admin@local.test"),
                new Claim(ClaimTypes.Role, RolesParqueo.Administrador),
            ],
            IdentityConstants.ApplicationScheme);
        var ticket = new AuthenticationTicket(
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties
            {
                IssuedUtc = DateTimeOffset.UtcNow,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(15),
            },
            IdentityConstants.ApplicationScheme);
        string cookie = formato.Protect(ticket);

        using var autenticado = fabrica.CreateClient();
        autenticado.DefaultRequestHeaders.Add("Cookie", $".Parqueo.Identity={cookie}");
        var conCookie = await autenticado.PostAsJsonAsync("/api/automoviles", new
        {
            color = "Azul",
            anio = 2022,
            fabricante = "Kia",
            tipo = "sedán",
        });

        Assert.Equal(HttpStatusCode.Created, conCookie.StatusCode);
    }

    private static HttpClient ClienteConPerfil(FabricaApi fabrica, string perfil)
    {
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Prueba-Perfil", perfil);
        return cliente;
    }
}
