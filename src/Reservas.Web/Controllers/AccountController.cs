using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

/// <summary>Inicio de sesión, registro y cierre de sesión. Cada intento queda en la bitácora; 5 fallos bloquean la cuenta 15 minutos.</summary>
public class AccountController : Controller
{
    private readonly AuthService _auth;
    private readonly AuditoriaService _auditoria;
    private readonly ILogger<AccountController> _logger;

    public AccountController(AuthService auth, AuditoriaService auditoria, ILogger<AccountController> logger)
    {
        _auth = auth;
        _auditoria = auditoria;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        // Limpia una cookie vencida o inválida antes de mostrar el formulario.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        UsuarioDto? usuario;
        try
        {
            usuario = await _auth.AutenticarAsync(model.Email, model.Password);
        }
        catch (DomainException ex)
        {
            // Cuenta bloqueada temporalmente.
            await Auditar("Inicio de sesión bloqueado", $"Usuario: {model.Email}", "Anónimo");
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }

        if (usuario is null)
        {
            await Auditar("Inicio de sesión fallido", $"Usuario: {model.Email}", "Anónimo");
            // Mensaje genérico: no revela si el usuario existe.
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            return View(model);
        }

        await IniciarSesionAsync(usuario, model.RecordarSesion);
        await Auditar("Inicio de sesión", $"Usuario: {usuario.Email}", usuario.NombreCompleto, usuario.Id);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Registro()
        => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new RegistroViewModel());

    /// <summary>Registro público: crea un Cliente, o un Propietario si lo pide. Nunca crea administradores.</summary>
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Registro(RegistroViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var usuario = await _auth.RegistrarAsync(model.NombreCompleto, model.Email, model.Telefono, model.Password, model.EsPropietario);
            await IniciarSesionAsync(usuario, recordar: false);
            await Auditar("Registro de usuario", $"Usuario: {usuario.Email} ({usuario.Rol})", usuario.NombreCompleto, usuario.Id);
            TempData["Ok"] = "Cuenta creada. ¡Bienvenido!";
            return RedirectToAction("Index", "Home");
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await Auditar("Cierre de sesión", null);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    /// <summary>Mensaje de restricción cuando un rol intenta una función no permitida.</summary>
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private async Task IniciarSesionAsync(UsuarioDto usuario, bool recordar)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Rol)
        };
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var propiedades = new AuthenticationProperties { IsPersistent = recordar };
        if (recordar) propiedades.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad), propiedades);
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
