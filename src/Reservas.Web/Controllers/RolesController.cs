using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;
using Reservas.Web.Authorization;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

/// <summary>Matriz de permisos por rol (Modulo.Accion). El Administrador siempre tiene todos y no se edita.</summary>
[Authorize(Policy = Permisos.RolesVer)]
public class RolesController : Controller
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

    public async Task<IActionResult> Index()
    {
        var total = (await _permisos.CatalogoAsync()).Count;
        var roles = new List<RolResumenViewModel>();
        foreach (var rol in Enum.GetValues<Rol>())
        {
            roles.Add(new RolResumenViewModel
            {
                Nombre = rol.ToString(),
                Descripcion = Descripciones.TryGetValue(rol, out var d) ? d : string.Empty,
                TotalPermisos = rol == Rol.Administrador ? total : (await _permisos.PermisosDeRolAsync(rol)).Count,
                TotalCatalogo = total,
                Bloqueado = rol == Rol.Administrador
            });
        }
        return View(roles);
    }

    [HttpGet]
    public async Task<IActionResult> Editar(string id)
    {
        if (!Enum.TryParse<Rol>(id, ignoreCase: true, out var rol)) return NotFound();
        return View(await Construir(rol));
    }

    [HttpPost]
    [Authorize(Policy = Permisos.RolesEditar)]
    public async Task<IActionResult> Editar(string id, string[]? permisos)
    {
        if (!Enum.TryParse<Rol>(id, ignoreCase: true, out var rol)) return NotFound();

        try
        {
            var (agregados, quitados) = await _permisos.GuardarPermisosDeRolAsync(rol, permisos ?? Array.Empty<string>());
            PermisosCache.Invalidar(_cache);

            if (agregados.Count > 0 || quitados.Count > 0)
            {
                await _auditoria.RegistrarAsync("Permisos actualizados", "Rol", rol.ToString(),
                    $"Agregados: {(agregados.Count == 0 ? "ninguno" : string.Join(", ", agregados))}. " +
                    $"Quitados: {(quitados.Count == 0 ? "ninguno" : string.Join(", ", quitados))}.");
            }

            TempData["Ok"] = $"Permisos del rol {rol} actualizados.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task<RolPermisosViewModel> Construir(Rol rol)
    {
        var catalogo = await _permisos.CatalogoAsync();
        var asignados = rol == Rol.Administrador
            ? catalogo.Select(p => p.Nombre).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : await _permisos.PermisosDeRolAsync(rol);

        var modelo = new RolPermisosViewModel { Rol = rol.ToString(), Bloqueado = rol == Rol.Administrador };
        foreach (var grupo in catalogo.GroupBy(p => p.Modulo))
        {
            var modulo = new ModuloPermisosViewModel { Modulo = grupo.Key };
            foreach (var permiso in grupo)
            {
                modulo.Permisos.Add(new PermisoItemViewModel
                {
                    Nombre = permiso.Nombre,
                    Accion = permiso.Nombre.Substring(permiso.Nombre.IndexOf('.') + 1),
                    Descripcion = permiso.Descripcion,
                    Marcado = asignados.Contains(permiso.Nombre)
                });
            }
            modelo.Modulos.Add(modulo);
        }
        return modelo;
    }
}
