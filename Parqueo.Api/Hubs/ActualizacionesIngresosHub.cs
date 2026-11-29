using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Parqueo.Api.Hubs;

/// <summary>
/// Canal de notificación del API al MVC. Los clientes reciben únicamente un aviso para
/// volver a consultar sus filtros; el hub no acepta escrituras ni publica datos personales.
/// </summary>
public sealed class ActualizacionesIngresosHub : Hub
{
}

/// <summary>Publica un aviso después de una escritura exitosa en /api/ingresos.</summary>
public sealed class NotificarCambiosIngresosAttribute : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        await next();

        var solicitud = context.HttpContext.Request;
        var respuesta = context.HttpContext.Response;
        bool esEscritura = HttpMethods.IsPost(solicitud.Method)
            || HttpMethods.IsPut(solicitud.Method)
            || HttpMethods.IsPatch(solicitud.Method)
            || HttpMethods.IsDelete(solicitud.Method);

        if (esEscritura && respuesta.StatusCode is >= 200 and < 300)
        {
            var hub = context.HttpContext.RequestServices.GetRequiredService<IHubContext<ActualizacionesIngresosHub>>();
            await hub.Clients.All.SendAsync("IngresosActualizados", context.HttpContext.RequestAborted);
        }
    }
}
