using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Parqueo.Mvc.Infraestructura;
using Parqueo.Mvc.Modelos;
using Parqueo.Mvc.Servicios;

namespace Parqueo.Mvc.Controladores;

/// <summary>Panel de actividad por parqueo, fecha y tipo de movimiento.</summary>
[Route("graficas")]
public sealed class GraficasController : ControladorBase
{
    private static readonly string[] Tipos = ["sedán", "4x4", "moto"];

    public GraficasController(ClienteApiParqueo api) : base(api)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? provincia,
        int? idParqueo,
        DateOnly? fecha,
        string? movimiento,
        string? tipoPrimario,
        string? tipoSecundario,
        CancellationToken cancelacion)
    {
        var respuestaParqueos = await Api.ListarTodosLosParqueosAsync(cancelacion);
        RegistrarOrigen(respuestaParqueos);
        if (!respuestaParqueos.Exito)
        {
            return ErrorApi(respuestaParqueos);
        }

        var parqueos = respuestaParqueos.Datos!
            .OrderBy(p => p.NombreProvincia, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var provincias = parqueos.Select(p => p.NombreProvincia)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        string provinciaSeleccionada = provincias.FirstOrDefault(p =>
            string.Equals(p, provincia, StringComparison.CurrentCultureIgnoreCase)) ?? provincias.FirstOrDefault() ?? string.Empty;
        var parqueosProvincia = parqueos.Where(p =>
            string.Equals(p.NombreProvincia, provinciaSeleccionada, StringComparison.CurrentCultureIgnoreCase)).ToList();
        int? parqueoSeleccionado = parqueosProvincia.Any(p => p.Id == idParqueo)
            ? idParqueo
            : parqueosProvincia.FirstOrDefault()?.Id;

        string movimientoSeleccionado = string.Equals(movimiento, "Salida", StringComparison.OrdinalIgnoreCase)
            ? "Salida"
            : "Entrada";
        DateOnly fechaSeleccionada = fecha ?? FechaCostaRicaHoy();
        string primario = Tipos.Contains(tipoPrimario ?? string.Empty, StringComparer.Ordinal) ? tipoPrimario! : "sedán";
        string secundario = Tipos.Contains(tipoSecundario ?? string.Empty, StringComparer.Ordinal) ? tipoSecundario! : "4x4";
        if (string.Equals(primario, secundario, StringComparison.Ordinal))
        {
            secundario = Tipos.First(t => !string.Equals(t, primario, StringComparison.Ordinal));
        }

        EstadisticasHorariasApi? estadisticas = null;
        string? error = null;
        if (parqueoSeleccionado is int id)
        {
            var respuesta = await Api.ObtenerEstadisticasHorariasAsync(
                id, fechaSeleccionada, movimientoSeleccionado, primario, secundario, cancelacion);
            RegistrarOrigen(respuesta);
            if (respuesta.Exito)
            {
                estadisticas = respuesta.Datos;
            }
            else
            {
                error = respuesta.MensajeError;
            }
        }

        return View(new GraficasViewModel(
            provincias,
            parqueosProvincia.Select(p => new SelectListItem($"{p.Nombre} (#{p.Id})", p.Id.ToString(), p.Id == parqueoSeleccionado)).ToArray(),
            Tipos.Select(t => new SelectListItem(TiposAutomovil.Etiqueta(t), t)).ToArray(),
            provinciaSeleccionada,
            parqueoSeleccionado,
            fechaSeleccionada,
            movimientoSeleccionado,
            primario,
            secundario,
            estadisticas,
            error,
            fechaSeleccionada == FechaCostaRicaHoy()));
    }

    /// <summary>JSON de la misma consulta del API, usado al recibir el aviso de SignalR.</summary>
    [HttpGet("datos")]
    public async Task<IActionResult> Datos(
        int idParqueo,
        DateOnly fecha,
        string movimiento,
        string tipoPrimario,
        string tipoSecundario,
        CancellationToken cancelacion)
    {
        var respuesta = await Api.ObtenerEstadisticasHorariasAsync(
            idParqueo, fecha, movimiento, tipoPrimario, tipoSecundario, cancelacion);
        RegistrarOrigen(respuesta);
        if (!respuesta.Exito)
        {
            return StatusCode((int)respuesta.Estado, respuesta.Problema);
        }

        return Json(respuesta.Datos);
    }

    private static DateOnly FechaCostaRicaHoy()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zona).DateTime);
    }
}
