using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Contracts;
using Reservas.Api.Seguridad;
using Reservas.Application.Listados;
using Reservas.Application.Reservaciones;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Api.Controllers;

/// <summary>Panel del propietario/administrador: ocupación del día y respuesta a las reservas. (El tiempo real con SignalR vive en la aplicación web.)</summary>
[ApiController]
[Route("api/panel")]
public class PanelController : ControllerBase
{
    private readonly GestionReservasService _gestion;
    private readonly ListadosService _listados;

    public PanelController(GestionReservasService gestion, ListadosService listados)
    {
        _gestion = gestion;
        _listados = listados;
    }

    /// <summary>Reservas de hoy, pendientes por responder y porcentaje de mesas ocupadas.</summary>
    [HttpGet]
    [Authorize(Policy = Permisos.PanelVer)]
    public async Task<ActionResult<DashboardDto>> Resumen(CancellationToken ct)
        => Ok(await _gestion.PanelAsync(User.ComoActor(), ct));

    /// <summary>Reservas de sus restaurantes con filtros opcionales: estado, día (yyyy-MM-dd) y texto (cliente o restaurante).</summary>
    [HttpGet("reservas")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<ActionResult<Pagina<ReservaDto>>> Reservas(EstadoReserva? estado, DateOnly? fecha, string? texto,
        int? pagina, int? tamano, CancellationToken ct)
        => Ok(await _listados.ReservasGestionAsync(User.ComoActor(), estado, fecha, texto, pagina, tamano, ct));

    /// <summary>Pendiente → Aprobada. Se avisa al cliente por correo.</summary>
    [HttpPost("reservas/{id:int}/aprobar")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> Aprobar(int id, CancellationToken ct)
    {
        await _gestion.AprobarAsync(User.ComoActor(), id, ct);
        return NoContent();
    }

    /// <summary>Pendiente → Rechazada (con motivo opcional). Se avisa al cliente por correo.</summary>
    [HttpPost("reservas/{id:int}/rechazar")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> Rechazar(int id, RechazoSolicitud solicitud, CancellationToken ct)
    {
        await _gestion.RechazarAsync(User.ComoActor(), id, solicitud.Motivo, ct);
        return NoContent();
    }

    /// <summary>Aprobada → En mesa (el cliente llegó).</summary>
    [HttpPost("reservas/{id:int}/en-mesa")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> EnMesa(int id, CancellationToken ct)
    {
        await _gestion.MarcarEnMesaAsync(User.ComoActor(), id, ct);
        return NoContent();
    }

    /// <summary>En mesa → Completada.</summary>
    [HttpPost("reservas/{id:int}/completar")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> Completar(int id, CancellationToken ct)
    {
        await _gestion.CompletarAsync(User.ComoActor(), id, ct);
        return NoContent();
    }

    /// <summary>Aprobada → No-show (el cliente no llegó).</summary>
    [HttpPost("reservas/{id:int}/no-show")]
    [Authorize(Policy = Permisos.ReservasGestionar)]
    public async Task<IActionResult> NoShow(int id, CancellationToken ct)
    {
        await _gestion.MarcarNoShowAsync(User.ComoActor(), id, ct);
        return NoContent();
    }
}
