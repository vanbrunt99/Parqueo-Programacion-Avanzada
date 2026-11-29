using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Parqueo.Mvc.Hubs;

namespace Parqueo.Mvc.Servicios;

/// <summary>Reenvía al navegador los avisos de escritura que publica el API con SignalR.</summary>
public sealed class PuenteActualizacionesParqueo : BackgroundService
{
    private readonly Uri _urlHubApi;
    private readonly IHubContext<GraficasHub> _hubMvc;
    private readonly ILogger<PuenteActualizacionesParqueo> _logger;

    public PuenteActualizacionesParqueo(
        IConfiguration configuracion,
        IHubContext<GraficasHub> hubMvc,
        ILogger<PuenteActualizacionesParqueo> logger)
    {
        string? urlApi = configuracion["Api:UrlBase"];
        if (!Uri.TryCreate(urlApi, UriKind.Absolute, out var baseApi))
        {
            throw new InvalidOperationException("Api:UrlBase debe ser una URL absoluta para SignalR.");
        }

        _urlHubApi = new Uri(baseApi, "hubs/ingresos");
        _hubMvc = hubMvc;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken cancelacion)
    {
        await using var conexion = new HubConnectionBuilder()
            .WithUrl(_urlHubApi)
            .WithAutomaticReconnect()
            .Build();

        conexion.On("IngresosActualizados", async () =>
            await _hubMvc.Clients.All.SendAsync("IngresosActualizados", CancellationToken.None));

        while (!cancelacion.IsCancellationRequested)
        {
            try
            {
                if (conexion.State == HubConnectionState.Disconnected)
                {
                    await conexion.StartAsync(cancelacion);
                    _logger.LogInformation("SignalR conectado al API en {Url}", _urlHubApi);
                }

                await Task.Delay(TimeSpan.FromSeconds(2), cancelacion);
            }
            catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                _logger.LogWarning(error, "SignalR no está disponible en el API; se intentará reconectar.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), cancelacion);
                }
                catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
