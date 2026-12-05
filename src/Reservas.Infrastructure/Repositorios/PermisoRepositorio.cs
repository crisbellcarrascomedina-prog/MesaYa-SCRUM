using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class PermisoRepositorio : IPermisoRepositorio
{
    private readonly AppDbContext _db;
    public PermisoRepositorio(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Permiso>> ListarAsync(CancellationToken ct = default)
        => await _db.Permisos.AsNoTracking().OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> NombresDeRolAsync(Rol rol, CancellationToken ct = default)
        => await _db.RolPermisos.AsNoTracking()
            .Where(rp => rp.Rol == rol)
            .Select(rp => rp.Permiso!.Nombre)
            .ToListAsync(ct);

    public async Task ReemplazarPermisosDeRolAsync(Rol rol, IReadOnlyCollection<string> nombres, CancellationToken ct = default)
    {
        var elegidos = nombres.ToList();
        var idsElegidos = await _db.Permisos.Where(p => elegidos.Contains(p.Nombre)).Select(p => p.Id).ToListAsync(ct);
        var actuales = await _db.RolPermisos.Where(rp => rp.Rol == rol).ToListAsync(ct);

        _db.RolPermisos.RemoveRange(actuales.Where(rp => !idsElegidos.Contains(rp.PermisoId)));

        var yaAsignados = actuales.Select(rp => rp.PermisoId).ToHashSet();
        foreach (var id in idsElegidos.Where(id => !yaAsignados.Contains(id)))
            _db.RolPermisos.Add(new RolPermiso(rol, id));
    }
}
