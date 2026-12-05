using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Contracts;
using Reservas.Api.Seguridad;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Api.Controllers;

/// <summary>Inicio de sesión con JWT. Cada intento queda en la bitácora; 5 fallos bloquean la cuenta 15 minutos.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly AuditoriaService _auditoria;
    private readonly PermisoService _permisos;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthService auth, AuditoriaService auditoria, PermisoService permisos, ITokenService tokens,
        ILogger<AuthController> logger)
    {
        _auth = auth;
        _auditoria = auditoria;
        _permisos = permisos;
        _tokens = tokens;
        _logger = logger;
    }

    /// <summary>Devuelve un token Bearer. 401 si las credenciales son incorrectas; 423 si la cuenta está bloqueada.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginRespuesta), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login([FromBody] LoginSolicitud solicitud, CancellationToken ct)
    {
        UsuarioDto? usuario;
        try
        {
            usuario = await _auth.AutenticarAsync(solicitud.Email, solicitud.Password, ct);
        }
        catch (DomainException ex)
        {
            await Auditar("Inicio de sesión bloqueado", $"Usuario: {solicitud.Email}", "Anónimo");
            return Problem(statusCode: StatusCodes.Status423Locked, title: "Cuenta bloqueada", detail: ex.Message);
        }

        if (usuario is null)
        {
            await Auditar("Inicio de sesión fallido", $"Usuario: {solicitud.Email}", "Anónimo");
            // Mensaje genérico: no revela si el usuario existe.
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales incorrectas",
                detail: "Correo o contraseña incorrectos.");
        }

        var (token, expira) = _tokens.Crear(usuario);
        await Auditar("Inicio de sesión", $"Usuario: {usuario.Email}", usuario.NombreCompleto, usuario.Id);

        var sesion = new UsuarioSesionDto(usuario.Id, usuario.Email, usuario.NombreCompleto, usuario.Rol);
        return Ok(new LoginRespuesta(token, expira, sesion, await PermisosEfectivosAsync(usuario.Rol, ct)));
    }

    /// <summary>Registro público: crea un Cliente (o un Propietario). El rol Administrador no se obtiene registrándose. Devuelve ya el token.</summary>
    [AllowAnonymous]
    [HttpPost("registro")]
    [ProducesResponseType(typeof(LoginRespuesta), StatusCodes.Status201Created)]
    public async Task<IActionResult> Registro([FromBody] RegistroSolicitud solicitud, CancellationToken ct)
    {
        var usuario = await _auth.RegistrarAsync(solicitud.NombreCompleto, solicitud.Email, solicitud.Telefono,
            solicitud.Password, solicitud.EsPropietario, ct);
        var (token, expira) = _tokens.Crear(usuario);
        await Auditar("Registro de usuario", $"Usuario: {usuario.Email} ({usuario.Rol})", usuario.NombreCompleto, usuario.Id);

        var sesion = new UsuarioSesionDto(usuario.Id, usuario.Email, usuario.NombreCompleto, usuario.Rol);
        return StatusCode(StatusCodes.Status201Created,
            new LoginRespuesta(token, expira, sesion, await PermisosEfectivosAsync(usuario.Rol, ct)));
    }

    /// <summary>Datos de la sesión actual y sus permisos efectivos.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(LoginRespuesta), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();

        var rol = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var sesion = new UsuarioSesionDto(id, User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            User.Identity?.Name ?? string.Empty, rol);
        return Ok(new { usuario = sesion, permisos = await PermisosEfectivosAsync(rol, ct) });
    }

    /// <summary>El token JWT no se puede invalidar en el servidor: el cliente debe descartarlo. Aquí solo queda el registro.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await Auditar("Cierre de sesión", null);
        return NoContent();
    }

    private async Task<IReadOnlyList<string>> PermisosEfectivosAsync(string rol, CancellationToken ct)
    {
        if (!Enum.TryParse<Rol>(rol, ignoreCase: true, out var rolValido)) return Array.Empty<string>();

        // El Administrador siempre tiene todos los permisos del catálogo.
        if (rolValido == Rol.Administrador)
            return (await _permisos.CatalogoAsync(ct)).Select(p => p.Nombre).ToList();

        return (await _permisos.PermisosDeRolAsync(rolValido, ct)).OrderBy(n => n).ToList();
    }

    /// <summary>La bitácora nunca debe impedir iniciar o cerrar sesión.</summary>
    private async Task Auditar(string accion, string? detalle, string? nombre = null, int? id = null)
    {
        try
        {
            await _auditoria.RegistrarAsync(accion, "Sesión", id?.ToString(), detalle, nombre, id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar el evento de auditoría '{Accion}'.", accion);
        }
    }
}
