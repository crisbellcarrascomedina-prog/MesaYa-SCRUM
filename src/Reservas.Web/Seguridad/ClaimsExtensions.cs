using System.Security.Claims;
using Reservas.Application;
using Reservas.Application.Seguridad;

namespace Reservas.Web.Seguridad;

public static class ClaimsExtensions
{
    public static int UsuarioId(this ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

    /// <summary>Quien ejecuta la operación: su id y si es administrador del sistema.</summary>
    public static Actor ComoActor(this ClaimsPrincipal usuario) => new(usuario.UsuarioId(), usuario.IsInRole(Roles.Administrador));
}
