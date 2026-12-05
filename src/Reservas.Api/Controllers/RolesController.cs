using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Reservas.Api.Authorization;
using Reservas.Api.Contracts;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Api.Controllers;

/// <summary>Matriz de permisos por rol (Modulo.Accion). El Administrador siempre tiene todos y no se edita.</summary>
[ApiController]
[Route("api/roles")]
public class RolesController : ControllerBase
{
    private static readonly Dictionary<Rol, string> Descripciones = new()
    {
        [Rol.Administrador] = "Acceso total al sistema. No se puede restringir.",
        [Rol.Propietario] = "Administra sus restaurantes: perfil, mesas y reservas. Sus permisos se pueden ajustar.",
        [Rol.Cliente] = "Reserva mesas y gestiona sus propias reservas. Sus permisos se pueden ajustar."
    };

    private readonly PermisoService _permisos;
    private readonly AuditoriaService _auditoria;
    private readonly IMemoryCache _cache;

    public RolesController(PermisoService permisos, AuditoriaService auditoria, IMemoryCache cache)
    {
        _permisos = permisos;
        _auditoria = auditoria;
        _cache = cache;
    }

    [HttpGet]
    [Authorize(Policy = Permisos.RolesVer)]
    public async Task<ActionResult<IReadOnlyList<RolResumenDto>>> Listar(CancellationToken ct)
    {
        var total = (await _permisos.CatalogoAsync(ct)).Count;
        var roles = new List<RolResumenDto>();
        foreach (var rol in Enum.GetValues<Rol>())
        {
            var asignados = rol == Rol.Administrador ? total : (await _permisos.PermisosDeRolAsync(rol, ct)).Count;
            roles.Add(new RolResumenDto(rol.ToString(), Descripciones.TryGetValue(rol, out var d) ? d : string.Empty,
                asignados, total, rol == Rol.Administrador));
        }
        return Ok(roles);
    }

    /// <summary>Permisos del rol agrupados por módulo, indicando cuáles tiene asignados.</summary>
    [HttpGet("{rol}")]
    [Authorize(Policy = Permisos.RolesVer)]
    public async Task<ActionResult<RolPermisosDto>> Obtener(string rol, CancellationToken ct)
    {
        if (!TryRol(rol, out var valido)) return NotFound();

        var catalogo = await _permisos.CatalogoAsync(ct);
        var asignados = valido == Rol.Administrador
            ? catalogo.Select(p => p.Nombre).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : await _permisos.PermisosDeRolAsync(valido, ct);

        var modulos = catalogo
            .GroupBy(p => p.Modulo)
            .Select(g => new ModuloPermisosDto(g.Key, g
                .Select(p => new PermisoRolDto(p.Nombre, p.Nombre[(p.Nombre.IndexOf('.') + 1)..], p.Descripcion,
                    asignados.Contains(p.Nombre)))
                .ToList()))
            .ToList();

        return Ok(new RolPermisosDto(valido.ToString(), valido == Rol.Administrador, modulos));
    }

    /// <summary>Deja al rol exactamente con los permisos enviados. Los cambios quedan en la bitácora.</summary>
    [HttpPut("{rol}/permisos")]
    [Authorize(Policy = Permisos.RolesEditar)]
    public async Task<ActionResult<CambioPermisosDto>> GuardarPermisos(string rol, PermisosRolSolicitud solicitud,
        CancellationToken ct)
    {
        if (!TryRol(rol, out var valido)) return NotFound();

        var (agregados, quitados) = await _permisos.GuardarPermisosDeRolAsync(valido, solicitud.Permisos, ct);
        PermisosCache.Invalidar(_cache);

        if (agregados.Count > 0 || quitados.Count > 0)
        {
            await _auditoria.RegistrarAsync("Permisos actualizados", "Rol", valido.ToString(),
                $"Agregados: {(agregados.Count == 0 ? "ninguno" : string.Join(", ", agregados))}. " +
                $"Quitados: {(quitados.Count == 0 ? "ninguno" : string.Join(", ", quitados))}.", ct: ct);
        }

        return Ok(new CambioPermisosDto(valido.ToString(), agregados, quitados));
    }

    private static bool TryRol(string texto, out Rol rol)
        => Enum.TryParse(texto, ignoreCase: true, out rol) && Enum.IsDefined(typeof(Rol), rol);
}
