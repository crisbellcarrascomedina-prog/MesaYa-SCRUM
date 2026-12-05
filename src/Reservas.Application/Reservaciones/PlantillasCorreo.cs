using System.Globalization;
using System.Net;
using Reservas.Domain.Entities;

namespace Reservas.Application.Reservaciones;

/// <summary>
/// Contenido de los correos (HU-22). Todo texto escrito por usuarios se codifica con HtmlEncode para que no pueda
/// inyectar HTML en el correo.
/// </summary>
public static class PlantillasCorreo
{
    public const string Marca = "MesaYa";

    private static readonly CultureInfo Es = CrearCulturaEs();

    private static CultureInfo CrearCulturaEs()
    {
        try { return CultureInfo.GetCultureInfo("es-DO"); }
        catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; } // servidores con InvariantGlobalization
    }

    private static string H(string? texto) => WebUtility.HtmlEncode(texto ?? string.Empty);

    private static string FechaTexto(Reserva r) => r.Fecha.ToString("dddd d 'de' MMMM 'de' yyyy", Es);
    private static string HoraTexto(Reserva r) => new DateTime(2000, 1, 1).Add(r.Hora).ToString("h:mm tt", CultureInfo.InvariantCulture);

    private static string Fila(string etiqueta, string? valor) => string.IsNullOrWhiteSpace(valor)
        ? string.Empty
        : $"<tr><td style=\"padding:4px 12px 4px 0;color:#6b7f8a\">{etiqueta}</td><td style=\"padding:4px 0\"><strong>{H(valor)}</strong></td></tr>";

    private static string Detalle(Reserva r, bool incluirCliente = false) =>
        "<table style=\"border-collapse:collapse;margin:12px 0\">"
        + Fila("Restaurante", r.Restaurante?.Nombre)
        + Fila("Dirección", r.Restaurante?.Direccion)
        + Fila("Teléfono", r.Restaurante?.Telefono)
        + Fila("Fecha", FechaTexto(r))
        + Fila("Hora", HoraTexto(r))
        + Fila("Personas", r.NumeroPersonas.ToString(CultureInfo.InvariantCulture))
        + Fila("Mesa", r.Mesa?.Numero)
        + (incluirCliente ? Fila("Cliente", r.Cliente?.NombreCompleto) + Fila("Correo del cliente", r.Cliente?.Email) + Fila("Teléfono del cliente", r.Cliente?.Telefono) : string.Empty)
        + Fila("Comentarios", r.Comentarios)
        + "</table>";

    private static string Envolver(string titulo, string contenido) =>
        "<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;color:#1c2b33\">"
        + $"<div style=\"background:#08394f;color:#fff;padding:16px 20px;border-radius:10px 10px 0 0\"><strong style=\"font-size:18px\">🍽️ {Marca}</strong></div>"
        + "<div style=\"border:1px solid #e0e9ed;border-top:0;padding:20px;border-radius:0 0 10px 10px\">"
        + $"<h2 style=\"margin:0 0 12px;font-size:18px\">{H(titulo)}</h2>{contenido}"
        + $"<p style=\"color:#8aa3ad;font-size:12px;margin-top:24px\">Este es un mensaje automático de {Marca}. Por favor no responda a este correo.</p>"
        + "</div></div>";

    // ---- Al cliente ----

    public static (string Asunto, string Cuerpo) SolicitudRecibida(Reserva r) => ($"{Marca}: recibimos tu solicitud de reserva",
        Envolver("Solicitud recibida",
            $"<p>Hola {H(r.Cliente?.NombreCompleto)},</p>"
            + $"<p>Recibimos tu solicitud de reserva en <strong>{H(r.Restaurante?.Nombre)}</strong>. Está <strong>pendiente de confirmación</strong>; "
            + "te avisaremos por este medio cuando el restaurante responda.</p>"
            + Detalle(r)));

    public static (string Asunto, string Cuerpo) Aprobada(Reserva r) => ($"{Marca}: tu reserva fue aprobada",
        Envolver("¡Reserva aprobada!",
            $"<p>Hola {H(r.Cliente?.NombreCompleto)},</p>"
            + $"<p>Tu reserva en <strong>{H(r.Restaurante?.Nombre)}</strong> ha sido <strong>aprobada</strong>. ¡Te esperamos!</p>"
            + Detalle(r)
            + "<p style=\"font-size:13px;color:#6b7f8a\">Si no puedes asistir, cancélala desde «Mis reservas» para liberar la mesa.</p>"));

    public static (string Asunto, string Cuerpo) Rechazada(Reserva r)
    {
        var motivo = string.IsNullOrWhiteSpace(r.MotivoRechazo) ? string.Empty : $"<p><strong>Motivo:</strong> {H(r.MotivoRechazo)}</p>";
        return ($"{Marca}: tu reserva no pudo confirmarse", Envolver("Reserva no disponible",
            $"<p>Hola {H(r.Cliente?.NombreCompleto)},</p>"
            + $"<p>Lamentamos informarte que tu reserva en <strong>{H(r.Restaurante?.Nombre)}</strong> no pudo ser confirmada.</p>"
            + motivo + Detalle(r)
            + "<p>Puedes intentar con otra fecha u horario.</p>"));
    }

    public static (string Asunto, string Cuerpo) Cancelada(Reserva r) => ($"{Marca}: reserva cancelada",
        Envolver("Reserva cancelada",
            $"<p>Hola {H(r.Cliente?.NombreCompleto)},</p>"
            + "<p>Confirmamos que tu reserva fue <strong>cancelada</strong>. La mesa quedó liberada.</p>"
            + Detalle(r)));

    public static (string Asunto, string Cuerpo) Recordatorio(Reserva r) => ($"{Marca}: recordatorio de tu reserva",
        Envolver("Te recordamos tu reserva",
            $"<p>Hola {H(r.Cliente?.NombreCompleto)},</p>"
            + $"<p>Pronto tienes una reserva en <strong>{H(r.Restaurante?.Nombre)}</strong>.</p>"
            + Detalle(r)
            + "<p style=\"font-size:13px;color:#6b7f8a\">¿No podrás asistir? Cancélala desde «Mis reservas» para que otra persona use la mesa.</p>"));

    // ---- Al propietario ----

    public static (string Asunto, string Cuerpo) NuevaReservaPropietario(Reserva r) => ($"{Marca}: nueva reserva por responder en {r.Restaurante?.Nombre}",
        Envolver("Nueva reserva pendiente",
            $"<p>Hola {H(r.Restaurante?.Propietario?.NombreCompleto)},</p>"
            + $"<p>Llegó una nueva solicitud para <strong>{H(r.Restaurante?.Nombre)}</strong>. Entra al panel para aprobarla o rechazarla.</p>"
            + Detalle(r, incluirCliente: true)));

    public static (string Asunto, string Cuerpo) CancelacionPropietario(Reserva r) => ($"{Marca}: un cliente canceló su reserva en {r.Restaurante?.Nombre}",
        Envolver("Reserva cancelada por el cliente",
            $"<p>Hola {H(r.Restaurante?.Propietario?.NombreCompleto)},</p>"
            + "<p>El cliente canceló su reserva y la mesa quedó libre.</p>"
            + Detalle(r, incluirCliente: true)));
}
