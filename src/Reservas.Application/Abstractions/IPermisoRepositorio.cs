using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

public interface IPermisoRepositorio
{
    Task<IReadOnlyList<Permiso>> ListarAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> NombresDeRolAsync(Rol rol, CancellationToken ct = default);

    /// <summary>Deja al rol exactamente con los permisos indicados (agrega y quita). Guarda con IUnitOfWork.</summary>
    Task ReemplazarPermisosDeRolAsync(Rol rol, IReadOnlyCollection<string> nombres, CancellationToken ct = default);
}
