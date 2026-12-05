using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

public interface INotificacionRepositorio
{
    Task AgregarAsync(NotificacionCorreo notificacion, CancellationToken ct = default);
}
