using System.Net;
using System.Text.RegularExpressions;
using Parqueo.Model.Entidades;
using Parqueo.Mvc.Tests.Infraestructura;

namespace Parqueo.Mvc.Tests;

public sealed class AutorizacionMvcPruebas
{
    [Fact]
    public async Task Anonimo_LectorYCajero_RespetanLosPermisosYElCajeroCierraLaEstancia()
    {
        using var origen = new OrigenJson();
        using var api = origen.CrearApi();
        using var mvc = new MvcEnMemoria(api);
        using var anonimo = mvc.CrearNavegador("Anonimo");
        using var lector = mvc.CrearNavegador(RolesParqueo.SoloLectura);
        using var cajero = mvc.CrearNavegador(RolesParqueo.Cajero);

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/Automoviles")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/Ingresos/Crear")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync("/Ingresos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.GetAsync("/Ingresos/Crear")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lector.GetAsync("/Ingresos/Cobros")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cajero.GetAsync("/Ingresos/Crear")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cajero.GetAsync("/Automoviles/Crear")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cajero.GetAsync("/Ingresos/RegistrarSalida/16")).StatusCode);

        var respuestaFormulario = await cajero.GetAsync("/Ingresos/RegistrarSalida/16");
        string html = await respuestaFormulario.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(token.Success, "El formulario de salida debe incluir token antiforgery.");
        var formulario = new Dictionary<string, string>
        {
            ["FechaHoraSalida"] = "2026-10-17T09:05",
            ["__RequestVerificationToken"] = token.Groups[1].Value,
        };
        var guardado = await cajero.PostAsync("/Ingresos/RegistrarSalida/16", new FormUrlEncodedContent(formulario));
        Assert.Equal(HttpStatusCode.Redirect, guardado.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cajero.GetAsync("/Ingresos/Cobros")).StatusCode);
        string cobros = await (await cajero.GetAsync("/Ingresos/Cobros")).Content.ReadAsStringAsync();
        Assert.Contains(">#16</td>", cobros);
        Assert.Contains("₡", cobros);
    }
}
