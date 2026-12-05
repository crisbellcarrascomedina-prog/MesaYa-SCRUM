using Microsoft.Extensions.Logging;
using Reservas.Application.Abstractions;
using Reservas.Application.Reservaciones;
using Reservas.Domain.Entities;

namespace Reservas.Application.Notificaciones;

/// <summary>
/// HU-22 · Notificaciones por correo. Decide a quién se avisa en cada evento de la reserva, envía el correo y deja
/// constancia de cada intento (enviado, fallido o SMTP sin configurar). Ningún método lanza excepciones: si el correo
/// falla, la operación de reserva que lo originó sigue su curso.
/// </summary>
public class NotificacionesService
{
    /// <summary>Por defecto no se recuerda una reserva aprobada hace menos de 2 h (el cliente acaba de recibir la confirmación).</summary>
    public const int MinutosTrasAprobacionPorDefecto = 120;

    private readonly IEmailSender _correo;
    private readonly INotificacionRepositorio _registro;
    private readonly IReservaRepositorio _reservas;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _reloj;
    private readonly ILogger<NotificacionesService> _logger;

    public NotificacionesService(IEmailSender correo, INotificacionRepositorio registro, IReservaRepositorio reservas,
        IUnitOfWork uow, TimeProvider reloj, ILogger<NotificacionesService> logger)
    {
        _correo = correo;
        _registro = registro;
        _reservas = reservas;
        _uow = uow;
        _reloj = reloj;
        _logger = logger;
    }

    /// <summary>Cliente: «recibimos tu solicitud». Propietario: «tienes una reserva por responder».</summary>
    public async Task SolicitudRecibidaAsync(Reserva reserva, CancellationToken ct = default)
    {
        var (asuntoCliente, cuerpoCliente) = PlantillasCorreo.SolicitudRecibida(reserva);
        await EnviarAsync(TipoNotificacion.SolicitudRecibida, reserva.Cliente?.Email, asuntoCliente, cuerpoCliente, reserva.Id, ct);

        var (asuntoDueno, cuerpoDueno) = PlantillasCorreo.NuevaReservaPropietario(reserva);
        await EnviarAsync(TipoNotificacion.NuevaReservaPropietario, reserva.Restaurante?.Propietario?.Email, asuntoDueno, cuerpoDueno, reserva.Id, ct);
    }

    /// <summary>Cliente: su reserva fue aprobada o rechazada (con el motivo). Otros estados no generan correo.</summary>
    public async Task RespuestaAsync(Reserva reserva, CancellationToken ct = default)
    {
        switch (reserva.Estado)
        {
            case EstadoReserva.Aprobada:
                var (asuntoA, cuerpoA) = PlantillasCorreo.Aprobada(reserva);
                await EnviarAsync(TipoNotificacion.ReservaAprobada, reserva.Cliente?.Email, asuntoA, cuerpoA, reserva.Id, ct);
                break;
            case EstadoReserva.Rechazada:
                var (asuntoR, cuerpoR) = PlantillasCorreo.Rechazada(reserva);
                await EnviarAsync(TipoNotificacion.ReservaRechazada, reserva.Cliente?.Email, asuntoR, cuerpoR, reserva.Id, ct);
                break;
        }
    }

    /// <summary>Cliente: confirmación de su cancelación. Propietario: la mesa quedó libre.</summary>
    public async Task CancelacionAsync(Reserva reserva, CancellationToken ct = default)
    {
        var (asuntoC, cuerpoC) = PlantillasCorreo.Cancelada(reserva);
        await EnviarAsync(TipoNotificacion.ReservaCancelada, reserva.Cliente?.Email, asuntoC, cuerpoC, reserva.Id, ct);

        var (asuntoP, cuerpoP) = PlantillasCorreo.CancelacionPropietario(reserva);
        await EnviarAsync(TipoNotificacion.CancelacionPropietario, reserva.Restaurante?.Propietario?.Email, asuntoP, cuerpoP, reserva.Id, ct);
    }

    /// <summary>
    /// Envía el recordatorio a los clientes con reserva Aprobada que empieza dentro de <paramref name="horasAntes"/> horas.
    /// Cada reserva se recuerda una sola vez (queda marcada). No se recuerda lo aprobado hace menos de
    /// <paramref name="minutosTrasAprobacion"/> minutos. Devuelve cuántos recordatorios se procesaron.
    /// </summary>
    public async Task<int> EnviarRecordatoriosAsync(int horasAntes, int minutosTrasAprobacion = MinutosTrasAprobacionPorDefecto,
        CancellationToken ct = default)
    {
        if (horasAntes < 1) return 0;

        var ahoraLocal = _reloj.GetLocalNow().DateTime;
        var ahoraUtc = _reloj.GetUtcNow().UtcDateTime;
        var ventana = TimeSpan.FromHours(horasAntes);

        var candidatas = await _reservas.PendientesDeRecordatorioAsync(
            DateOnly.FromDateTime(ahoraLocal), DateOnly.FromDateTime(ahoraLocal + ventana), ct);

        var procesadas = 0;
        foreach (var reserva in candidatas)
        {
            if (!reserva.NecesitaRecordatorio) continue;

            var falta = reserva.Inicio - ahoraLocal;
            if (falta <= TimeSpan.Zero || falta > ventana) continue;
            if (reserva.FechaRespuestaUtc is { } aprobada && ahoraUtc - aprobada < TimeSpan.FromMinutes(minutosTrasAprobacion)) continue;

            var (asunto, cuerpo) = PlantillasCorreo.Recordatorio(reserva);
            await EnviarAsync(TipoNotificacion.Recordatorio, reserva.Cliente?.Email, asunto, cuerpo, reserva.Id, ct);

            // Un solo intento por reserva: así un fallo persistente no genera un correo (y un registro) cada ciclo.
            reserva.MarcarRecordatorioEnviado();
            try { await _uow.GuardarCambiosAsync(ct); }
            catch (Exception ex) { _logger.LogError(ex, "No se pudo marcar el recordatorio de la reserva {ReservaId}.", reserva.Id); }
            procesadas++;
        }

        return procesadas;
    }

    private async Task EnviarAsync(TipoNotificacion tipo, string? destinatario, string asunto, string cuerpo, int reservaId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(destinatario)) return;

        ResultadoEnvio resultado;
        try
        {
            resultado = await _correo.EnviarAsync(destinatario, asunto, cuerpo, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al enviar el correo '{Asunto}' a {Destinatario}.", asunto, destinatario);
            resultado = ResultadoEnvio.Fallido(ex.Message);
        }

        try
        {
            await _registro.AgregarAsync(new NotificacionCorreo(tipo, destinatario, asunto, resultado.Estado, resultado.Error, reservaId), ct);
            await _uow.GuardarCambiosAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo registrar la notificación '{Asunto}' para {Destinatario}.", asunto, destinatario);
        }
    }
}
