using Parqueo.BusinessLogic.Consultas;

namespace Parqueo.Api.Dtos;

/// <summary>Respuesta del endpoint horario para el panel de monitoreo.</summary>
public sealed record EstadisticasHorariasRespuesta(
    int IdParqueo,
    DateOnly Fecha,
    string Movimiento,
    string TipoPrimario,
    string TipoSecundario,
    IReadOnlyList<EstadisticaVehiculosPorHora> Horas);
