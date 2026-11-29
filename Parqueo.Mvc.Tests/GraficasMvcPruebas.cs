using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Parqueo.Mvc.Tests.Infraestructura;

namespace Parqueo.Mvc.Tests;

/// <summary>Verifica el recorrido MVC → API → repositorio del panel de estadísticas horarias.</summary>
public abstract class GraficasMvcPruebasBase : MvcPruebasBase
{
    protected GraficasMvcPruebasBase(OrigenPruebas origen) : base(origen)
    {
    }

    [SkippableFact]
    public async Task Index_MuestraLosFiltrosYLasCuatroGraficas()
    {
        string html = await HtmlAsync(
            "/graficas?provincia=San%20Jos%C3%A9&idParqueo=1&fecha=2026-10-01&movimiento=Entrada&tipoPrimario=sed%C3%A1n&tipoSecundario=4x4");

        Assert.Contains("id=\"provincia\"", html);
        Assert.Contains("id=\"idParqueo\"", html);
        Assert.Contains("id=\"fecha\"", html);
        Assert.Contains("id=\"entrada\"", html);
        Assert.Contains("id=\"salida\"", html);
        Assert.Contains("data-serie=\"total\"", html);
        Assert.Contains("data-serie=\"tipoPrimario\"", html);
        Assert.Contains("data-serie=\"tipoSecundario\"", html);
        Assert.Contains("data-serie=\"otros\"", html);
        Assert.Contains("/lib/signalr/signalr.min.js", html);
        Assert.Contains("/js/graficas.js", html);
        Assert.Contains($"data-origen=\"{Origen.Nombre}\"", html);
    }

    [SkippableFact]
    public async Task Datos_DevuelveLas24HorasDesdeElApi()
    {
        var respuesta = await Navegador.GetAsync(
            "/graficas/datos?idParqueo=1&fecha=2026-10-01&movimiento=Entrada&tipoPrimario=sed%C3%A1n&tipoSecundario=4x4");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(24, cuerpo.GetProperty("horas").GetArrayLength());
        Assert.Equal(1, cuerpo.GetProperty("horas")[7].GetProperty("total").GetInt32());
    }
}

public sealed class GraficasMvcJsonPruebas : GraficasMvcPruebasBase
{
    public GraficasMvcJsonPruebas() : base(new OrigenJson())
    {
    }
}

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class GraficasMvcBaseDatosPruebas : GraficasMvcPruebasBase
{
    public GraficasMvcBaseDatosPruebas() : base(new OrigenBaseDatos())
    {
    }
}
