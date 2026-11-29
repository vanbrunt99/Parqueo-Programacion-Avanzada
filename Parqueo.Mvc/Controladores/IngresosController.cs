using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Parqueo.Mvc.Infraestructura;
using Parqueo.Mvc.Modelos;
using Parqueo.Mvc.Servicios;
using Parqueo.Model.Entidades;

namespace Parqueo.Mvc.Controladores;

/// <summary>
/// Mantenimiento de ingresos de automóviles mediante /api/ingresos: listado paginado,
/// detalles, crear (entrada), editar (por ejemplo, registrar la salida) y borrar. Las
/// opciones de automóvil y parqueo se cargan del API recorriendo todas sus páginas.
/// </summary>
public sealed class IngresosController : ControladorBase
{
    public const int TamanoPaginaPredeterminado = 10;

    private static readonly string[] Campos = ["IdAutomovil", "IdParqueo", "FechaHoraEntrada", "FechaHoraSalida"];

    public IngresosController(ClienteApiParqueo api)
        : base(api)
    {
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(int pagina = 1, int tamanoPagina = TamanoPaginaPredeterminado, CancellationToken cancelacion = default)
    {
        pagina = Math.Clamp(pagina, 1, PaginaMaxima);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, ClienteApiParqueo.TamanoMaximoPagina);
        var respuesta = await Api.ListarIngresosAsync(pagina, tamanoPagina, cancelacion);
        RegistrarOrigen(respuesta);
        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        var resultado = respuesta.Datos!;
        if (resultado.Registros.Count == 0 && resultado.TotalPaginas > 0 && pagina > resultado.TotalPaginas)
        {
            return RedirectToAction(nameof(Index), new { pagina = resultado.TotalPaginas, tamanoPagina });
        }

        return View(resultado);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Detalles(int id, string? volver, CancellationToken cancelacion)
    {
        var respuesta = await Api.ObtenerIngresoAsync(id, cancelacion);
        RegistrarOrigen(respuesta);
        if (respuesta.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El API no tiene un ingreso con consecutivo {id}.");
        }

        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        ViewData["Volver"] = UrlVolver(volver);
        return View(respuesta.Datos);
    }

    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpGet]
    public async Task<IActionResult> Crear(int? idAutomovil, string? volver, CancellationToken cancelacion)
    {
        ViewData["Volver"] = UrlVolver(volver);
        var formulario = new IngresoFormularioViewModel { IdAutomovil = idAutomovil };
        return await MostrarFormularioAsync(formulario, cancelacion);
    }

    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpPost]
    public async Task<IActionResult> Crear(IngresoFormularioViewModel formulario, string? volver, CancellationToken cancelacion)
    {
        ViewData["Volver"] = UrlVolver(volver);
        if (ModelState.IsValid
            && await EnviarFormularioAsync(() => Api.CrearIngresoAsync(formulario.ASolicitud(), cancelacion)) is { } respuesta)
        {
            RegistrarOrigen(respuesta);
            if (respuesta.Exito)
            {
                Aviso($"Se registró el ingreso #{respuesta.Datos!.Consecutivo} (API respondió {(int)respuesta.Estado}, origen {respuesta.OrigenDatos}).");
                return RedirectToAction(nameof(Detalles), new { id = respuesta.Datos.Consecutivo, volver });
            }

            AgregarErroresApi(respuesta, Campos);
        }

        return await MostrarFormularioAsync(formulario, cancelacion);
    }

    /// <summary>El cajero puede cerrar una estancia; los campos originales se recuperan del API.</summary>
    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpGet]
    public async Task<IActionResult> RegistrarSalida(int id, string? volver, CancellationToken cancelacion)
    {
        var respuesta = await Api.ObtenerIngresoAsync(id, cancelacion);
        RegistrarOrigen(respuesta);
        if (respuesta.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El API no tiene un ingreso con consecutivo {id}.");
        }

        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        if (respuesta.Datos!.FechaHoraSalida is not null)
        {
            Aviso("Este ingreso ya tiene registrada la salida.");
            return RedirectToAction(nameof(Detalles), new { id, volver });
        }

        ViewData["Volver"] = UrlVolver(volver);
        return View(new RegistrarSalidaViewModel
        {
            Consecutivo = id,
            Ingreso = respuesta.Datos,
            FechaHoraSalida = DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica")).DateTime,
                DateTimeKind.Unspecified),
            Volver = volver,
        });
    }

    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpPost]
    public async Task<IActionResult> RegistrarSalida(int id, RegistrarSalidaViewModel formulario, string? volver, CancellationToken cancelacion)
    {
        formulario.Consecutivo = id;
        formulario.Volver = volver;
        var actual = await Api.ObtenerIngresoAsync(id, cancelacion);
        RegistrarOrigen(actual);
        if (actual.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El ingreso {id} ya no existe en el API.");
        }

        if (!actual.Exito)
        {
            return ErrorApi(actual);
        }

        formulario.Ingreso = actual.Datos;
        if (actual.Datos!.FechaHoraSalida is not null)
        {
            ModelState.AddModelError(nameof(formulario.FechaHoraSalida), "Este ingreso ya tiene salida registrada.");
        }

        if (formulario.FechaHoraSalida is DateTime salida)
        {
            if (salida.Kind != DateTimeKind.Unspecified)
            {
                ModelState.AddModelError(nameof(formulario.FechaHoraSalida), "La fecha debe indicarse en hora local de Costa Rica, sin zona horaria.");
            }
            else if (salida <= actual.Datos.FechaHoraEntrada)
            {
                ModelState.AddModelError(nameof(formulario.FechaHoraSalida), "La salida debe ser posterior a la entrada.");
            }
        }

        if (!ModelState.IsValid)
        {
            ViewData["Volver"] = UrlVolver(volver);
            return View(formulario);
        }

        var ingreso = actual.Datos;
        var solicitud = new IngresoSolicitudApi(
            ingreso.Parqueo.Id,
            ingreso.Automovil.Id,
            DateTime.SpecifyKind(ingreso.FechaHoraEntrada, DateTimeKind.Unspecified),
            DateTime.SpecifyKind(formulario.FechaHoraSalida!.Value, DateTimeKind.Unspecified));
        var guardado = await Api.ActualizarIngresoAsync(id, solicitud, cancelacion);
        RegistrarOrigen(guardado);
        if (guardado.Exito)
        {
            Aviso($"Se registró la salida del ingreso #{id}; el API calculó duración y cobro.");
            return RedirectToAction(nameof(Detalles), new { id, volver });
        }

        if (guardado.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El ingreso {id} ya no existe en el API.");
        }

        AgregarErroresApi(guardado, [nameof(formulario.FechaHoraSalida)]);
        ViewData["Volver"] = UrlVolver(volver);
        return View(formulario);
    }

    /// <summary>Resumen de ingresos cerrados y cargos calculados por el API.</summary>
    [Authorize(Roles = RolesParqueo.Cajero + "," + RolesParqueo.Administrador)]
    [HttpGet]
    public async Task<IActionResult> Cobros(CancellationToken cancelacion)
    {
        var respuesta = await Api.ListarTodosLosIngresosAsync(cancelacion);
        RegistrarOrigen(respuesta);
        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        var cerrados = respuesta.Datos!
            .Where(ingreso => ingreso.FechaHoraSalida is not null)
            .OrderByDescending(ingreso => ingreso.FechaHoraSalida)
            .ToArray();
        return View(new CobrosViewModel(cerrados));
    }

    [Authorize(Roles = RolesParqueo.Administrador)]
    [HttpGet]
    public async Task<IActionResult> Editar(int id, string? volver, CancellationToken cancelacion)
    {
        var respuesta = await Api.ObtenerIngresoAsync(id, cancelacion);
        RegistrarOrigen(respuesta);
        if (respuesta.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El API no tiene un ingreso con consecutivo {id}.");
        }

        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        ViewData["Volver"] = UrlVolver(volver);
        return await MostrarFormularioAsync(IngresoFormularioViewModel.Desde(respuesta.Datos!), cancelacion);
    }

    [Authorize(Roles = RolesParqueo.Administrador)]
    [HttpPost]
    public async Task<IActionResult> Editar(int id, IngresoFormularioViewModel formulario, string? volver, CancellationToken cancelacion)
    {
        formulario.Consecutivo = id;
        ViewData["Volver"] = UrlVolver(volver);
        if (ModelState.IsValid
            && await EnviarFormularioAsync(() => Api.ActualizarIngresoAsync(id, formulario.ASolicitud(), cancelacion)) is { } respuesta)
        {
            RegistrarOrigen(respuesta);
            if (respuesta.NoEncontrado)
            {
                return NoEncontrado("Ingreso no encontrado", $"El ingreso {id} ya no existe en el API.");
            }

            if (respuesta.Exito)
            {
                Aviso($"Se actualizó el ingreso #{id} (API respondió {(int)respuesta.Estado}, origen {respuesta.OrigenDatos}).");
                return RedirectToAction(nameof(Detalles), new { id, volver });
            }

            AgregarErroresApi(respuesta, Campos);
        }

        return await MostrarFormularioAsync(formulario, cancelacion);
    }

    [Authorize(Roles = RolesParqueo.Administrador)]
    [HttpGet]
    public async Task<IActionResult> Borrar(int id, string? volver, CancellationToken cancelacion)
    {
        var respuesta = await Api.ObtenerIngresoAsync(id, cancelacion);
        RegistrarOrigen(respuesta);
        if (respuesta.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El API no tiene un ingreso con consecutivo {id}.");
        }

        if (!respuesta.Exito)
        {
            return ErrorApi(respuesta);
        }

        ViewData["Volver"] = UrlVolver(volver);
        return View(new BorrarIngresoViewModel(respuesta.Datos!));
    }

    [Authorize(Roles = RolesParqueo.Administrador)]
    [HttpPost]
    [ActionName("Borrar")]
    public async Task<IActionResult> BorrarConfirmado(int id, string? volver, CancellationToken cancelacion)
    {
        ViewData["Volver"] = UrlVolver(volver);
        var respuesta = await Api.BorrarIngresoAsync(id, cancelacion);
        RegistrarOrigen(respuesta);
        if (respuesta.Exito)
        {
            Aviso($"Se borró el ingreso #{id} (API respondió {(int)respuesta.Estado}, origen {respuesta.OrigenDatos}).");
            return Redirect(UrlVolver(volver));
        }

        if (respuesta.NoEncontrado)
        {
            return NoEncontrado("Ingreso no encontrado", $"El ingreso {id} ya no existe en el API.");
        }

        var ingreso = await Api.ObtenerIngresoAsync(id, cancelacion);
        return ingreso.Exito
            ? View(new BorrarIngresoViewModel(ingreso.Datos!, $"El API no pudo borrar el ingreso: {respuesta.MensajeError}"))
            : ErrorApi(respuesta);
    }

    /// <summary>Carga del API las opciones de automóvil y parqueo (todas las páginas) y muestra el formulario.</summary>
    private async Task<IActionResult> MostrarFormularioAsync(IngresoFormularioViewModel formulario, CancellationToken cancelacion)
    {
        if (Response.StatusCode == StatusCodes.Status503ServiceUnavailable)
        {
            // El API no respondió al guardar: se muestra lo escrito sin volver a pedir las listas.
            formulario.Automoviles = OpcionSeleccionada(formulario.IdAutomovil, "automóviles");
            formulario.Parqueos = OpcionSeleccionada(formulario.IdParqueo, "parqueos");
            return View(formulario);
        }

        var automoviles = await Api.ListarTodosLosAutomovilesAsync(null, cancelacion);
        var parqueos = await Api.ListarTodosLosParqueosAsync(cancelacion);
        RegistrarOrigen(parqueos);
        if (!automoviles.Exito)
        {
            return ErrorApi(automoviles);
        }

        if (!parqueos.Exito)
        {
            return ErrorApi(parqueos);
        }

        formulario.Automoviles = automoviles.Datos!
            .Select(a => new SelectListItem($"#{a.Id} · {a.Fabricante} {a.Color} {a.Anio} ({TiposAutomovil.Etiqueta(a.Tipo)})", a.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), a.Id == formulario.IdAutomovil))
            .ToList();
        formulario.Parqueos = parqueos.Datos!
            .Select(p => new SelectListItem($"#{p.Id} · {p.Nombre} ({p.NombreProvincia}) · {Formatos.Precio(p.PrecioPorHora)}/h", p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), p.Id == formulario.IdParqueo))
            .ToList();
        return View(formulario);
    }

    private static List<SelectListItem> OpcionSeleccionada(int? id, string entidad) =>
        id is int valor
            ? [new SelectListItem($"#{valor} (no se pudo cargar la lista de {entidad} del API)", valor.ToString(System.Globalization.CultureInfo.InvariantCulture), true)]
            : [];
}
