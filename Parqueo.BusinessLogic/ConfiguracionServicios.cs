using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Parqueo.BusinessLogic.Interfaces;
using Parqueo.BusinessLogic.Repositorios.BaseDatos;
using Parqueo.BusinessLogic.Repositorios.Json;
using Parqueo.Model.Contexto;

namespace Parqueo.BusinessLogic;

/// <summary>Origen de datos de los repositorios.</summary>
public enum OrigenDatos
{
    /// <summary>Archivos JSON locales (no requiere conexión a la base de datos).</summary>
    Json,

    /// <summary>PostgreSQL mediante el contexto de Entity Framework Core.</summary>
    BaseDatos,
}

/// <summary>
/// Registro de los repositorios en el contenedor de inyección de dependencias.
/// Quien consume las interfaces no sabe si los datos vienen de JSON o de PostgreSQL:
/// solo cambia el origen elegido aquí.
/// </summary>
public static class ConfiguracionServicios
{
    public static IServiceCollection AgregarRepositoriosParqueo(
        this IServiceCollection servicios,
        OrigenDatos origen,
        string? cadenaConexion = null,
        string? carpetaJson = null) =>
        servicios.AgregarRepositoriosParqueo(origen, origen, origen, cadenaConexion, carpetaJson);

    /// <summary>Permite elegir una fuente independiente para cada repositorio.</summary>
    public static IServiceCollection AgregarRepositoriosParqueo(
        this IServiceCollection servicios,
        OrigenDatos origenAutomoviles,
        OrigenDatos origenParqueos,
        OrigenDatos origenIngresos,
        string? cadenaConexion = null,
        string? carpetaJson = null)
    {
        var origenes = new[] { origenAutomoviles, origenParqueos, origenIngresos };
        if (origenes.Any(origen => !Enum.IsDefined(origen)))
        {
            throw new ArgumentOutOfRangeException(nameof(origenes), "Elija Json o BaseDatos para cada repositorio.");
        }

        bool usaBaseDatos = origenes.Contains(OrigenDatos.BaseDatos);
        bool usaJson = origenes.Contains(OrigenDatos.Json);
        if (usaBaseDatos)
        {
            if (string.IsNullOrWhiteSpace(cadenaConexion))
            {
                throw new InvalidOperationException(
                    "Falta la cadena de conexión 'ConnectionStrings:ParqueoDb'. Configúrela con dotnet user-secrets.");
            }

            servicios.AddDbContext<ParqueoContext>(opciones => opciones.UseNpgsql(cadenaConexion));
        }

        if (usaJson)
        {
            if (string.IsNullOrWhiteSpace(carpetaJson))
            {
                throw new InvalidOperationException("Falta la carpeta de los archivos JSON.");
            }

            servicios.AddSingleton(new FuenteDatosJson(carpetaJson));
        }

        RegistrarRepositorio<IAutomovilRepositorio, AutomovilRepositorioEf, AutomovilRepositorioJson>(
            servicios, origenAutomoviles);
        RegistrarRepositorio<IParqueoRepositorio, ParqueoRepositorioEf, ParqueoRepositorioJson>(
            servicios, origenParqueos);
        RegistrarRepositorio<IIngresoAutomovilRepositorio, IngresoAutomovilRepositorioEf, IngresoAutomovilRepositorioJson>(
            servicios, origenIngresos);

        return servicios;
    }

    private static void RegistrarRepositorio<TInterfaz, TEf, TJson>(IServiceCollection servicios, OrigenDatos origen)
        where TInterfaz : class
        where TEf : class, TInterfaz
        where TJson : class, TInterfaz
    {
        if (origen == OrigenDatos.BaseDatos)
        {
            servicios.AddScoped<TInterfaz, TEf>();
        }
        else
        {
            servicios.AddScoped<TInterfaz, TJson>();
        }
    }
}
