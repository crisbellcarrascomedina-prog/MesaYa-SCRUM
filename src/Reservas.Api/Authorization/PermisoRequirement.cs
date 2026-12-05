using Microsoft.AspNetCore.Authorization;

namespace Reservas.Api.Authorization;

/// <summary>Exige un permiso con formato Modulo.Accion (ej. Productos.Editar).</summary>
public sealed class PermisoRequirement : IAuthorizationRequirement
{
    public PermisoRequirement(string permiso) => Permiso = permiso;

    public string Permiso { get; }
}
