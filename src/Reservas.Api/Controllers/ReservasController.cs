using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Contracts;
using Reservas.Api.Seguridad;
using Reservas.Application.Listados;
using Reservas.Application.Reservaciones;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;

namespace Reservas.Api.Controllers;

/// <summary>Reservas del cliente.</summary>
[ApiController]
[Route("api/reservas")]
public class ReservasController : ControllerBase
{
    private readonly ReservaService _reservas;
    private readonly ListadosService _listados;

    public ReservasController(ReservaService reservas, ListadosService listados)
    {
        _reservas = reservas;
        _listados = listados;
    }

    /// <summary>
    /// Reserva la mesa libre más pequeña que alcance. 201 con la reserva en estado Pendiente;
    /// 409 si no hay mesas disponibles o otra persona tomó la mesa al mismo tiempo; 400 si se incumple una regla (fecha pasada, fuera de horario...).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Permisos.ReservasCrear)]
    [ProducesResponseType(typeof(ReservaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservaDto>> Crear(ReservaSolicitud solicitud, CancellationToken ct)
    {
        if (!TimeSpan.TryParseExact(solicitud.Hora, @"hh\:mm", CultureInfo.InvariantCulture, out var hora))
            throw new DomainException("La hora debe tener el formato HH:mm.");

        var creada = await _reservas.CrearAsync(User.UsuarioId(), solicitud.RestauranteId, solicitud.Fecha, hora,
            solicitud.NumeroPersonas, solicitud.Comentarios, ct);
        return CreatedAtAction(nameof(MisReservas), null, creada);
    }

    [HttpGet("mias")]
    [Authorize(Policy = Permisos.ReservasVerPropias)]
    public async Task<ActionResult<Pagina<ReservaDto>>> MisReservas(int? pagina, int? tamano, CancellationToken ct)
        => Ok(await _listados.MisReservasAsync(User.UsuarioId(), pagina, tamano, ct));

    /// <summary>Solo el dueño de la reserva puede cancelarla, y solo si está pendiente o aprobada.</summary>
    [HttpPost("{id:int}/cancelar")]
    [Authorize(Policy = Permisos.ReservasVerPropias)]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct)
    {
        await _reservas.CancelarAsync(User.UsuarioId(), id, ct);
        return NoContent();
    }
}
