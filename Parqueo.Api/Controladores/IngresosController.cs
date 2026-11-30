using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Api.Hubs;
using Parqueo.Api.Dtos;
using Parqueo.BusinessLogic.Interfaces;
using Parqueo.Model.Entidades;

namespace Parqueo.Api.Controladores;

/// <summary>
/// API de ingresos de automóviles (tabla prq_ingreso_automovil).
/// GET /api/ingresos, GET /api/ingresos/{id}, GET /api/ingresos/por-tipo,
/// GET /api/ingresos/por-provincia, GET /api/ingresos/precio-por-hora/{idParqueo},
/// POST /api/ingresos, PUT /api/ingresos/{id}, DELETE /api/ingresos/{id}.
/// Cada ingreso se devuelve con su automóvil, su parqueo y los campos personalizados
/// (duración en minutos, en horas y monto total), que son null si no hay salida.
/// </summary>
[Route("api/ingresos")]
[Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
[ServiceFilter(typeof(NotificarCambiosIngresosAttribute))]
public sealed class IngresosController : CrudControllerBase<PrqIngresoAutomovil, IngresoSolicitud, IngresoRespuesta>
{
    private readonly IIngresoAutomovilRepositorio _ingresos;

    public IngresosController(IIngresoAutomovilRepositorio ingresos)
        : base(ingresos)
    {
        _ingresos = ingresos;
    }

    /// <summary>Conteos horarios para gráficas en tiempo real (trabajo en clase 05).</summary>
    [AllowAnonymous]
    [HttpGet("estadisticas-horarias")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstadisticasHorariasRespuesta>> ObtenerEstadisticasHorarias(
        [FromQuery, Required(ErrorMessage = "Seleccione un parqueo.")]
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione un parqueo válido.")] int? idParqueo,
        [FromQuery, Required(ErrorMessage = "Indique la fecha de consulta.")] DateOnly? fecha,
        [FromQuery, Required(ErrorMessage = "Indique Entrada o Salida.")] Parqueo.BusinessLogic.Consultas.MovimientoVehiculo? movimiento,
        [FromQuery, Required(ErrorMessage = "Seleccione el tipo principal.")] string? tipoPrimario,
        [FromQuery, Required(ErrorMessage = "Seleccione el tipo secundario.")] string? tipoSecundario,
        CancellationToken cancelacion)
    {
        if (await _ingresos.ObtenerPrecioPorHoraPorParqueo(idParqueo!.Value, cancelacion) is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Parqueo no encontrado",
                detail: $"No existe un parqueo con id {idParqueo}.");
        }

        var horas = await _ingresos.ObtenerEstadisticasHorariasAsync(
            idParqueo.Value, fecha!.Value, movimiento!.Value, tipoPrimario!, tipoSecundario!, cancelacion);
        return Ok(new EstadisticasHorariasRespuesta(
            idParqueo.Value, fecha.Value, movimiento.Value.ToString(), tipoPrimario!, tipoSecundario!, horas));
    }

    protected override string NombreRecurso => "el ingreso";

    protected override int LlaveDe(PrqIngresoAutomovil entidad) => entidad.Consecutivo;

    protected override PrqIngresoAutomovil AEntidad(IngresoSolicitud solicitud, int id) => solicitud.AEntidad(id);

    protected override IngresoRespuesta ARespuesta(PrqIngresoAutomovil entidad) => entidad.ARespuesta();

    /// <summary>Todos los ingresos (ordenados por consecutivo) con automóvil y parqueo, paginados.</summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<IngresoRespuesta>>> Listar(
        [FromQuery] ParametrosPaginacion paginacion,
        CancellationToken cancelacion)
    {
        var ingresos = await _ingresos.ListarAsync(paginacion.ACriterio(), cancelacion);
        InformarTotal(await _ingresos.ContarAsync(cancelacion));
        return Ok(ingresos.Select(i => i.ARespuesta()).ToList());
    }

    /// <summary>
    /// Automóviles de un tipo (aproximado) que ingresaron entre <paramref name="desde"/> y
    /// <paramref name="hasta"/> (ambos incluidos, según la fecha y hora de entrada), con
    /// hora de entrada, hora de salida y monto a cancelar.
    /// </summary>
    /// <example>GET /api/ingresos/por-tipo?tipo=4x4&amp;desde=2026-10-01T00:00:00&amp;hasta=2026-10-31T23:59:59</example>
    [AllowAnonymous]
    [HttpGet("por-tipo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<IngresoListadoRespuesta>>> ListarPorTipo(
        [FromQuery, Required(ErrorMessage = "Indique el tipo de automóvil.")] string? tipo,
        [FromQuery, Required(ErrorMessage = "Indique la fecha y hora inicial (desde).")] DateTime? desde,
        [FromQuery, Required(ErrorMessage = "Indique la fecha y hora final (hasta).")] DateTime? hasta,
        [FromQuery] ParametrosPaginacion paginacion,
        CancellationToken cancelacion)
    {
        var resultado = await _ingresos.ListarPorTipoAsync(
            tipo!, Mapeos.FechaSinZona(desde!.Value, "desde"), Mapeos.FechaSinZona(hasta!.Value, "hasta"), paginacion.ACriterio(), cancelacion);
        return Ok(resultado.Select(r => r.ARespuesta()).ToList());
    }

    /// <summary>
    /// Automóviles que ingresaron entre <paramref name="desde"/> y <paramref name="hasta"/>
    /// a parqueos de la provincia indicada (aproximada), con hora de entrada, hora de salida
    /// y monto a cancelar.
    /// </summary>
    /// <example>GET /api/ingresos/por-provincia?provincia=heredia&amp;desde=2026-10-01T00:00:00&amp;hasta=2026-10-31T23:59:59</example>
    [AllowAnonymous]
    [HttpGet("por-provincia")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<IngresoListadoRespuesta>>> ListarPorProvincia(
        [FromQuery, Required(ErrorMessage = "Indique la provincia.")] string? provincia,
        [FromQuery, Required(ErrorMessage = "Indique la fecha y hora inicial (desde).")] DateTime? desde,
        [FromQuery, Required(ErrorMessage = "Indique la fecha y hora final (hasta).")] DateTime? hasta,
        [FromQuery] ParametrosPaginacion paginacion,
        CancellationToken cancelacion)
    {
        var resultado = await _ingresos.ListarPorProvinciaAsync(
            provincia!, Mapeos.FechaSinZona(desde!.Value, "desde"), Mapeos.FechaSinZona(hasta!.Value, "hasta"), paginacion.ACriterio(), cancelacion);
        return Ok(resultado.Select(r => r.ARespuesta()).ToList());
    }

    /// <summary>Función ObtenerPrecioPorHoraPorParqueo del Trabajo 02 expuesta por HTTP.</summary>
    [AllowAnonymous]
    [HttpGet("precio-por-hora/{idParqueo:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PrecioPorHoraRespuesta>> ObtenerPrecioPorHora(int idParqueo, CancellationToken cancelacion)
    {
        decimal? precio = await _ingresos.ObtenerPrecioPorHoraPorParqueo(idParqueo, cancelacion);
        return precio is decimal valor
            ? Ok(new PrecioPorHoraRespuesta(idParqueo, valor))
            : Problem(statusCode: StatusCodes.Status404NotFound, title: "Registro no encontrado",
                detail: $"No existe el parqueo con id {idParqueo}.");
    }

    /// <summary>
    /// El cajero puede registrar únicamente la salida de un ingreso aún abierto. La
    /// operación conserva automóvil, parqueo y entrada; los demás cambios requieren Admin.
    /// </summary>
    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpPut("{id:int}/salida")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IngresoRespuesta>> RegistrarSalida(
        int id,
        [FromBody] IngresoSalidaSolicitud solicitud,
        CancellationToken cancelacion)
    {
        var actual = await _ingresos.ObtenerPorIdAsync(id, cancelacion);
        if (actual is null)
        {
            return NoEncontrado(id);
        }

        if (actual.FechaHoraSalida is not null)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Salida ya registrada",
                detail: $"El ingreso {id} ya tiene registrada la salida.");
        }

        DateTime salida = solicitud.FechaHoraSalida!.Value;
        if (salida.Kind != DateTimeKind.Unspecified)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Fecha de salida inválida",
                detail: "La fecha de salida debe indicarse en hora local de Costa Rica, sin zona horaria.");
        }

        if (salida <= actual.FechaHoraEntrada)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Fecha de salida inválida",
                detail: "La salida debe ser posterior a la entrada.");
        }

        var actualizado = new PrqIngresoAutomovil
        {
            Consecutivo = actual.Consecutivo,
            IdParqueo = actual.IdParqueo,
            IdAutomovil = actual.IdAutomovil,
            FechaHoraEntrada = actual.FechaHoraEntrada,
            FechaHoraSalida = salida,
        };
        if (!await _ingresos.ActualizarAsync(actualizado, cancelacion))
        {
            return NoEncontrado(id);
        }

        var recargado = await _ingresos.ObtenerPorIdAsync(id, cancelacion);
        return recargado is null ? NoEncontrado(id) : Ok(recargado.ARespuesta());
    }
}
