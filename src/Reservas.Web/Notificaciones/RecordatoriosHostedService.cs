using Reservas.Application.Notificaciones;

namespace Reservas.Web.Notificaciones;

/// <summary>
/// HU-22 · Recordatorios. Cada pocos minutos busca las reservas Aprobadas que empiezan dentro de la ventana configurada
/// (por defecto 24 h) y envía un único recordatorio por reserva. Se ejecuta solo en la aplicación Web para que dos
/// procesos (Web y API) no envíen el mismo correo dos veces.
/// </summary>
public sealed class RecordatoriosHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<RecordatoriosHostedService> _logger;

    public RecordatoriosHostedService(IServiceScopeFactory scopes, IConfiguration config, ILogger<RecordatoriosHostedService> logger)
    {
        _scopes = scopes;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (bool.TryParse(_config["Notificaciones:Habilitado"], out var habilitado) && !habilitado)
        {
            _logger.LogInformation("Recordatorios por correo deshabilitados (Notificaciones:Habilitado = false).");
            return;
        }

        var horas = int.TryParse(_config["Notificaciones:HorasRecordatorio"], out var h) && h > 0 ? h : 24;
        var tras = int.TryParse(_config["Notificaciones:MinutosTrasAprobacion"], out var t) && t >= 0 ? t : NotificacionesService.MinutosTrasAprobacionPorDefecto;
        var minutos = int.TryParse(_config["Notificaciones:IntervaloMinutos"], out var m) && m > 0 ? m : 15;

        try
        {
            // Espera inicial para no competir con el arranque (migración y datos iniciales).
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var servicio = scope.ServiceProvider.GetRequiredService<NotificacionesService>();
                    var enviados = await servicio.EnviarRecordatoriosAsync(horas, tras, stoppingToken);
                    if (enviados > 0) _logger.LogInformation("Recordatorios procesados: {Cantidad}.", enviados);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Falló el ciclo de recordatorios; se reintentará en {Minutos} min.", minutos);
                }

                await Task.Delay(TimeSpan.FromMinutes(minutos), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Apagado normal de la aplicación.
        }
    }
}
