using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

public interface IAuditoriaRepositorio
{
    Task AgregarAsync(AuditLog registro, CancellationToken ct = default);
}
