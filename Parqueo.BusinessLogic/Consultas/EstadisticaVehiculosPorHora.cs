namespace Parqueo.BusinessLogic.Consultas;

/// <summary>Conteos de una hora para el total, dos tipos elegidos y el resto.</summary>
public sealed record EstadisticaVehiculosPorHora(
    int Hora,
    int Total,
    int TipoPrimario,
    int TipoSecundario,
    int Otros);

/// <summary>Construye las 24 horas del día a partir de los movimientos consultados.</summary>
public static class GeneradorEstadisticasHorarias
{
    public static IReadOnlyList<EstadisticaVehiculosPorHora> Crear(
        IEnumerable<(int Hora, string Tipo)> movimientos,
        string tipoPrimario,
        string tipoSecundario)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoPrimario);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoSecundario);
        if (string.Equals(tipoPrimario, tipoSecundario, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Seleccione dos tipos de automóvil diferentes.");
        }

        var conteos = new int[24, 3];
        foreach (var (hora, tipo) in movimientos)
        {
            if (hora is < 0 or > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(movimientos), "La hora debe estar entre 0 y 23.");
            }

            int columna = string.Equals(tipo, tipoPrimario, StringComparison.OrdinalIgnoreCase) ? 1
                : string.Equals(tipo, tipoSecundario, StringComparison.OrdinalIgnoreCase) ? 2
                : 0;
            conteos[hora, 0]++;
            if (columna > 0)
            {
                conteos[hora, columna]++;
            }
        }

        return Enumerable.Range(0, 24)
            .Select(hora => new EstadisticaVehiculosPorHora(
                hora,
                conteos[hora, 0],
                conteos[hora, 1],
                conteos[hora, 2],
                conteos[hora, 0] - conteos[hora, 1] - conteos[hora, 2]))
            .ToArray();
    }
}
