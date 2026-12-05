using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class AuditoriaRepositorio : IAuditoriaRepositorio
{
    private readonly AppDbContext _db;
    public AuditoriaRepositorio(AppDbContext db) => _db = db;

    public async Task AgregarAsync(AuditLog registro, CancellationToken ct = default)
        => await _db.AuditLogs.AddAsync(registro, ct);
}
