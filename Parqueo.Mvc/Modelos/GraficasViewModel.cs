using Microsoft.AspNetCore.Mvc.Rendering;
using Parqueo.Mvc.Servicios;

namespace Parqueo.Mvc.Modelos;

/// <summary>Filtros y datos de la pantalla de actividad vehicular.</summary>
public sealed record GraficasViewModel(
    IReadOnlyList<string> Provincias,
    IReadOnlyList<SelectListItem> Parqueos,
    IReadOnlyList<SelectListItem> Tipos,
    string Provincia,
    int? IdParqueo,
    DateOnly Fecha,
    string Movimiento,
    string TipoPrimario,
    string TipoSecundario,
    EstadisticasHorariasApi? Estadisticas,
    string? Error,
    bool EsHoy);
