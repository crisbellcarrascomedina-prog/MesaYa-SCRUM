using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Asigna un permiso a un rol.</summary>
public class RolPermiso : EntidadBase
{
    private RolPermiso() { }

    public RolPermiso(Rol rol, int permisoId)
    {
        if (!Enum.IsDefined(typeof(Rol), rol)) throw new DomainException("El rol no es válido.");
        if (permisoId <= 0) throw new DomainException("El permiso no es válido.");

        Rol = rol;
        PermisoId = permisoId;
    }

    public Rol Rol { get; private set; }
    public int PermisoId { get; private set; }
    public Permiso? Permiso { get; private set; }
}
