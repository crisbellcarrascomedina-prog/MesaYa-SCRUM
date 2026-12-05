using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Reservas.Application.Abstractions;

namespace Reservas.Infrastructure.Correo;

/// <summary>Configuración SMTP (sección "Correo" de appsettings.json).</summary>
public sealed record CorreoOpciones(string Host, int Puerto, string Remitente, string Clave, string NombreRemitente);

/// <summary>
/// Envía los correos de la HU-22 por SMTP y devuelve el resultado (Enviado, Fallido o NoConfigurado). Sin SMTP configurado
/// el correo no sale, se escribe una línea en el log y el sistema sigue funcionando. Nunca lanza excepciones.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly CorreoOpciones _opciones;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(CorreoOpciones opciones, ILogger<SmtpEmailSender> logger)
    {
        _opciones = opciones;
        _logger = logger;
    }

    public async Task<ResultadoEnvio> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.Host) || string.IsNullOrWhiteSpace(_opciones.Remitente))
        {
            _logger.LogWarning("Correo no configurado. Correo simulado para {Destinatario} — Asunto: {Asunto}", destinatario, asunto);
            return ResultadoEnvio.NoConfigurado();
        }

        try
        {
            using var mensaje = new MailMessage
            {
                From = new MailAddress(_opciones.Remitente, _opciones.NombreRemitente),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true
            };
            mensaje.To.Add(destinatario);

            using var cliente = new SmtpClient(_opciones.Host, _opciones.Puerto)
            {
                Credentials = new NetworkCredential(_opciones.Remitente, _opciones.Clave),
                EnableSsl = true
            };
            await cliente.SendMailAsync(mensaje, ct);
            return ResultadoEnvio.Enviado();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo a {Destinatario}", destinatario);
            return ResultadoEnvio.Fallido(ex.GetBaseException().Message);
        }
    }
}
