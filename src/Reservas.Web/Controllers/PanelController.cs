using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Reservaciones;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;
using Reservas.Web.Models;
using Reservas.Web.Seguridad;

namespace Reservas.Web.Controllers;

/// <summary>Panel del propietario/administrador: ocupación del día en tiempo real y gestión de las reservas recibidas.</summary>
[Authorize(Policy = Permisos.PanelVer)]
public class PanelController : Controller
{
    private readonly GestionReservasService _gestion;
    private readonly ListadosService _listados;

    public PanelController(GestionReservasService gestion, ListadosService listados)
    {
        _gestion = gestion;
        _listados = listados;
    }

    public async Task<IActionResult> Index() => View(await _gestion.PanelAsync(User.ComoActor()));

    /// <summary>Solo el contenido del panel (lo pide el navegador cuando llega un aviso de SignalR).</summary>
    [HttpGet]
    public async Task<IActionResult> Contenido() => PartialView("_Contenido", await _gestion.PanelAsync(User.ComoActor()));

    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> Reservas(string? estado, string? fecha, string? texto, int? pagina)
    {
        EstadoReserva? filtroEstado = Enum.TryParse<EstadoReserva>(estado, ignoreCase: true, out var e) ? e : null;
        DateOnly? filtroFecha = DateOnly.TryParse(fecha, out var f) ? f : null;

        return View(new PanelReservasViewModel
        {
            Pagina = await _listados.ReservasGestionAsync(User.ComoActor(), filtroEstado, filtroFecha, texto, pagina),
            Estado = filtroEstado?.ToString(),
            Fecha = filtroFecha,
            Texto = texto
        });
    }

    [HttpPost, Authorize(Policy = Permisos.ReservasGestionar)]
    public Task<IActionResult> Aprobar(int id, string? volverA)
        => Responder(() => _gestion.AprobarAsync(User.ComoActor(), id), "Reserva aprobada. Se avisó al cliente por correo.", volverA);

    [HttpPost, Authorize(Policy = Permisos.ReservasGestionar)]
    public Task<IActionResult> Rechazar(int id, string? motivo, string? volverA)
        => Responder(() => _gestion.RechazarAsync(User.ComoActor(), id, motivo), "Reserva rechazada. Se avisó al cliente por correo.", volverA);

    [HttpPost, Authorize(Policy = Permisos.ReservasGestionar)]
    public Task<IActionResult> EnMesa(int id, string? volverA)
        => Responder(() => _gestion.MarcarEnMesaAsync(User.ComoActor(), id), "El cliente fue sentado en su mesa.", volverA);

    [HttpPost, Authorize(Policy = Permisos.ReservasGestionar)]
    public Task<IActionResult> Completar(int id, string? volverA)
        => Responder(() => _gestion.CompletarAsync(User.ComoActor(), id), "Reserva completada.", volverA);

    [HttpPost, Authorize(Policy = Permisos.ReservasGestionar)]
    public Task<IActionResult> NoShow(int id, string? volverA)
        => Responder(() => _gestion.MarcarNoShowAsync(User.ComoActor(), id), "Reserva marcada como no-show.", volverA);

    private async Task<IActionResult> Responder(Func<Task> accion, string mensajeOk, string? volverA)
    {
        try
        {
            await accion();
            TempData["Ok"] = mensajeOk;
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }

        return volverA == "reservas" ? RedirectToAction(nameof(Reservas)) : RedirectToAction(nameof(Index));
    }
}
