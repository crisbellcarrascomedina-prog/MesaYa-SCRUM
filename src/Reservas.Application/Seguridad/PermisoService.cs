using Reservas.Application.Abstractions;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

public sealed record PermisoDto(string Nombre, string Modulo, string? Descripcion);

/// <summary>Consulta y edición de los permisos de cada rol.</summary>
public class PermisoService
{
    private readonly IPermisoRepositorio _permisos;
    private readonly IUnitOfWork _uow;

    public PermisoService(IPermisoRepositorio permisos, IUnitOfWork uow)
    {
        _permisos = permisos;
        _uow = uow;
    }

    public async Task<IReadOnlyList<PermisoDto>> CatalogoAsync(CancellationToken ct = default)
        => (await _permisos.ListarAsync(ct))
            .OrderBy(p => p.Modulo).ThenBy(p => p.Nombre)
            .Select(p => new PermisoDto(p.Nombre, p.Modulo, p.Descripcion))
            .ToList();

    public async Task<HashSet<string>> PermisosDeRolAsync(Rol rol, CancellationToken ct = default)
        => new(await _permisos.NombresDeRolAsync(rol, ct), StringComparer.OrdinalIgnoreCase);

    public async Task<bool> RolTienePermisoAsync(Rol rol, string permiso, CancellationToken ct = default)
        => (await PermisosDeRolAsync(rol, ct)).Contains(permiso);

    /// <summary>Reemplaza los permisos del rol. Ignora nombres que no existen. El Administrador no se puede restringir.</summary>
    public async Task<(IReadOnlyList<string> Agregados, IReadOnlyList<string> Quitados)> GuardarPermisosDeRolAsync(
        Rol rol, IEnumerable<string> permisos, CancellationToken ct = default)
    {
        if (rol == Rol.Administrador)
            throw new DomainException("El rol Administrador siempre tiene todos los permisos y no se puede modificar.");

        var catalogo = (await _permisos.ListarAsync(ct)).ToDictionary(p => p.Nombre, StringComparer.OrdinalIgnoreCase);
        var elegidos = (permisos ?? Array.Empty<string>())
            .Where(n => n is not null && catalogo.ContainsKey(n))
            .Select(n => catalogo[n].Nombre)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var antes = await PermisosDeRolAsync(rol, ct);
        var agregados = elegidos.Where(n => !antes.Contains(n)).OrderBy(n => n).ToList();
        var quitados = antes.Where(n => !elegidos.Contains(n, StringComparer.OrdinalIgnoreCase)).OrderBy(n => n).ToList();

        await _permisos.ReemplazarPermisosDeRolAsync(rol, elegidos, ct);
        await _uow.GuardarCambiosAsync(ct);
        return (agregados, quitados);
    }
}
