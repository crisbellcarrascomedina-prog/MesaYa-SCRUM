using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Web.Authorization;

/// <summary>Claves de la caché de permisos por rol (se invalida al editar un rol en /Roles).</summary>
public static class PermisosCache
{
    public static string Clave(Rol rol) => "permisos:" + rol;

    public static void Invalidar(IMemoryCache cache)
    {
        foreach (var rol in Enum.GetValues<Rol>()) cache.Remove(Clave(rol));
    }
}

/// <summary>
/// Autoriza si el rol del usuario tiene el permiso. El Administrador siempre pasa (no puede quedar bloqueado
/// fuera del sistema). Los permisos de cada rol se guardan 5 minutos en memoria.
/// </summary>
public sealed class PermisoAuthorizationHandler : AuthorizationHandler<PermisoRequirement>
{
    private readonly PermisoService _permisos;
    private readonly IMemoryCache _cache;

    public PermisoAuthorizationHandler(PermisoService permisos, IMemoryCache cache)
    {
        _permisos = permisos;
        _cache = cache;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequirement requirement)
    {
        if (context.User.IsInRole(Roles.Administrador))
        {
            context.Succeed(requirement);
            return;
        }

        foreach (var claim in context.User.FindAll(ClaimTypes.Role))
        {
            if (!Enum.TryParse<Rol>(claim.Value, ignoreCase: true, out var rol)) continue;

            var permisos = await PermisosDeRolAsync(rol);
            if (permisos.Contains(requirement.Permiso))
            {
                context.Succeed(requirement);
                return;
            }
        }
    }

    private async Task<HashSet<string>> PermisosDeRolAsync(Rol rol)
    {
        var permisos = await _cache.GetOrCreateAsync(PermisosCache.Clave(rol), entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return _permisos.PermisosDeRolAsync(rol);
        });
        return permisos ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
}
