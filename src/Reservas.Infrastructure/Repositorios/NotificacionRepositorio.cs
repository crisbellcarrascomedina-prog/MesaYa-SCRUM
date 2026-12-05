using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class NotificacionRepositorio : INotificacionRepositorio
{
    private readonly AppDbContext _db;
    public NotificacionRepositorio(AppDbContext db) => _db = db;

    public async Task AgregarAsync(NotificacionCorreo notificacion, CancellationToken ct = default)
        => await _db.Notificaciones.AddAsync(notificacion, ct);
}
