using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Contracts;
using Reservas.Application.Seguridad;

namespace Reservas.Api.Controllers;

/// <summary>Administración de usuarios: alta, edición, estado, contraseña y desbloqueo.</summary>
[ApiController]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioAdminService _usuarios;
    private readonly AuthService _auth;

    public UsuariosController(UsuarioAdminService usuarios, AuthService auth)
    {
        _usuarios = usuarios;
        _auth = auth;
    }

    [HttpGet]
    [Authorize(Policy = Permisos.UsuariosVer)]
    public async Task<ActionResult<IReadOnlyList<UsuarioAdminDto>>> Listar(CancellationToken ct)
        => Ok(await _usuarios.ListarAsync(ct));

    [HttpGet("{id:int}")]
    [Authorize(Policy = Permisos.UsuariosVer)]
    public async Task<ActionResult<UsuarioAdminDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _usuarios.ObtenerAsync(id, ct));

    /// <summary>Crea el usuario (contraseña de al menos 8 caracteres; rol Administrador, Propietario o Cliente).</summary>
    [HttpPost]
    [Authorize(Policy = Permisos.UsuariosCrear)]
    public async Task<ActionResult<UsuarioAdminDto>> Crear(UsuarioCrearSolicitud solicitud, CancellationToken ct)
    {
        var creado = await _auth.CrearUsuarioAsync(solicitud.Email, solicitud.NombreCompleto,
            solicitud.Password, solicitud.Rol, solicitud.Telefono, ct);
        var usuario = await _usuarios.ObtenerAsync(creado.Id, ct);
        return CreatedAtAction(nameof(Obtener), new { id = usuario.Id }, usuario);
    }

    /// <summary>Cambia nombre y rol. Debe quedar siempre al menos un administrador activo.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Permisos.UsuariosEditar)]
    public async Task<ActionResult<UsuarioAdminDto>> Actualizar(int id, UsuarioEditarSolicitud solicitud, CancellationToken ct)
        => Ok(await _usuarios.ActualizarAsync(id, solicitud.NombreCompleto, solicitud.Rol, ct));

    /// <summary>No se puede desactivar la propia cuenta ni al último administrador activo.</summary>
    [HttpPatch("{id:int}/estado")]
    [Authorize(Policy = Permisos.UsuariosEditar)]
    public async Task<ActionResult<UsuarioAdminDto>> CambiarEstado(int id, EstadoSolicitud solicitud, CancellationToken ct)
    {
        var actual = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId) ? usuarioId : 0;
        await _usuarios.CambiarEstadoAsync(id, solicitud.Activo, actual, ct);
        return Ok(await _usuarios.ObtenerAsync(id, ct));
    }

    [HttpPost("{id:int}/desbloquear")]
    [Authorize(Policy = Permisos.UsuariosEditar)]
    public async Task<IActionResult> Desbloquear(int id, CancellationToken ct)
    {
        await _usuarios.DesbloquearAsync(id, ct);
        return NoContent();
    }

    /// <summary>Asigna una contraseña nueva y desbloquea la cuenta.</summary>
    [HttpPut("{id:int}/password")]
    [Authorize(Policy = Permisos.UsuariosEditar)]
    public async Task<IActionResult> RestablecerPassword(int id, PasswordSolicitud solicitud, CancellationToken ct)
    {
        await _usuarios.RestablecerPasswordAsync(id, solicitud.Password, ct);
        return NoContent();
    }
}
