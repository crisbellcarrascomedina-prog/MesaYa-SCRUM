using Reservas.Domain.Entities;

namespace Reservas.Application.Notificaciones;

public sealed record NotificacionDto(int Id, DateTime FechaUtc, TipoNotificacion Tipo, string Destinatario, string Asunto,
    EstadoEnvio Estado, string? Error, int? ReservaId)
{
    public DateTime FechaLocal => DateTime.SpecifyKind(FechaUtc, DateTimeKind.Utc).ToLocalTime();

    public string TipoTexto => Tipo switch
    {
        TipoNotificacion.SolicitudRecibida => "Solicitud recibida",
        TipoNotificacion.NuevaReservaPropietario => "Nueva reserva (propietario)",
        TipoNotificacion.ReservaAprobada => "Reserva aprobada",
        TipoNotificacion.ReservaRechazada => "Reserva rechazada",
        TipoNotificacion.ReservaCancelada => "Cancelación (cliente)",
        TipoNotificacion.CancelacionPropietario => "Cancelación (propietario)",
        TipoNotificacion.Recordatorio => "Recordatorio",
        _ => Tipo.ToString()
    };
}
