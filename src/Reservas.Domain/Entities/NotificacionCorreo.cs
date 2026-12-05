using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Qué motivó el correo.</summary>
public enum TipoNotificacion
{
    /// <summary>Al cliente: recibimos su solicitud y queda pendiente.</summary>
    SolicitudRecibida = 0,
    /// <summary>Al propietario: llegó una reserva por responder.</summary>
    NuevaReservaPropietario = 1,
    ReservaAprobada = 2,
    ReservaRechazada = 3,
    /// <summary>Al cliente: confirmación de que canceló.</summary>
    ReservaCancelada = 4,
    /// <summary>Al propietario: el cliente canceló.</summary>
    CancelacionPropietario = 5,
    /// <summary>Al cliente: recordatorio antes de la reserva.</summary>
    Recordatorio = 6
}

public enum EstadoEnvio
{
    Enviado = 0,
    /// <summary>El servidor de correo rechazó el envío o no respondió.</summary>
    Fallido = 1,
    /// <summary>No hay SMTP configurado: el correo no salió (queda registrado para que se note).</summary>
    NoConfigurado = 2
}

/// <summary>Registro de cada correo que el sistema intentó enviar (HU-22).</summary>
public class NotificacionCorreo : EntidadBase
{
    private NotificacionCorreo()
    {
        Destinatario = string.Empty;
        Asunto = string.Empty;
    }

    public NotificacionCorreo(TipoNotificacion tipo, string destinatario, string asunto, EstadoEnvio estado, string? error, int? reservaId)
    {
        if (string.IsNullOrWhiteSpace(destinatario)) throw new DomainException("El destinatario es obligatorio.");
        Tipo = tipo;
        Destinatario = Recortar(destinatario, 120)!;
        Asunto = Recortar(asunto, 200) ?? string.Empty;
        Estado = estado;
        Error = Recortar(error, 500);
        ReservaId = reservaId;
    }

    public TipoNotificacion Tipo { get; private set; }
    public string Destinatario { get; private set; }
    public string Asunto { get; private set; }
    public EstadoEnvio Estado { get; private set; }
    public string? Error { get; private set; }
    public int? ReservaId { get; private set; }
    public Reserva? Reserva { get; private set; }

    private static string? Recortar(string? texto, int max)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim().Length <= max ? texto.Trim() : texto.Trim()[..max];
}
