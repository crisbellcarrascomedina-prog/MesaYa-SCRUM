using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

/// <summary>Resultado de un intento de envío (nunca se lanza una excepción: el correo no puede deshacer una reserva).</summary>
public sealed record ResultadoEnvio(EstadoEnvio Estado, string? Error = null)
{
    public static ResultadoEnvio Enviado() => new(EstadoEnvio.Enviado);
    public static ResultadoEnvio NoConfigurado() => new(EstadoEnvio.NoConfigurado, "SMTP no configurado.");
    public static ResultadoEnvio Fallido(string error) => new(EstadoEnvio.Fallido, error);
}

public interface IEmailSender
{
    Task<ResultadoEnvio> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default);
}
