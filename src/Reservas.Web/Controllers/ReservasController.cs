using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Web.Models;
using Reservas.Web.Seguridad;

namespace Reservas.Web.Controllers;

/// <summary>Reservas del cliente: pedir una mesa, ver sus reservas y cancelarlas.</summary>
public class ReservasController : Controller
{
    private readonly ReservaService _reservas;
    private readonly RestauranteService _restaurantes;
    private readonly ListadosService _listados;

    public ReservasController(ReservaService reservas, RestauranteService restaurantes, ListadosService listados)
    {
        _reservas = reservas;
        _restaurantes = restaurantes;
        _listados = listados;
    }

    [HttpGet]
    [Authorize(Policy = Permisos.ReservasCrear)]
    public async Task<IActionResult> Nueva(int id)
    {
        try
        {
            return View(new ReservaFormViewModel
            {
                RestauranteId = id,
                Fecha = DateOnly.FromDateTime(DateTime.Today),
                Restaurante = await _restaurantes.ObtenerAsync(id)
            });
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    [Authorize(Policy = Permisos.ReservasCrear)]
    public async Task<IActionResult> Nueva(ReservaFormViewModel model)
    {
        RestauranteDto restaurante;
        try { restaurante = await _restaurantes.ObtenerAsync(model.RestauranteId); }
        catch (KeyNotFoundException) { return NotFound(); }
        model.Restaurante = restaurante;

        if (!ModelState.IsValid) return View(model);
        if (!TimeSpan.TryParseExact(model.Hora, @"hh\:mm", CultureInfo.InvariantCulture, out var hora))
        {
            ModelState.AddModelError(nameof(model.Hora), "La hora no es válida.");
            return View(model);
        }

        try
        {
            await _reservas.CrearAsync(User.UsuarioId(), model.RestauranteId, model.Fecha!.Value, hora, model.NumeroPersonas, model.Comentarios);
            TempData["Ok"] = "Reserva solicitada. Queda pendiente hasta que el restaurante la apruebe; le avisaremos por correo.";
            return RedirectToAction(nameof(Mis));
        }
        catch (DomainException ex)
        {
            // Incluye "sin mesas disponibles" y "la mesa acaba de ser reservada por otro cliente".
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Authorize(Policy = Permisos.ReservasVerPropias)]
    public async Task<IActionResult> Mis(int? pagina)
        => View(new ListadoViewModel<ReservaDto> { Pagina = await _listados.MisReservasAsync(User.UsuarioId(), pagina) });

    [HttpPost]
    [Authorize(Policy = Permisos.ReservasVerPropias)]
    public async Task<IActionResult> Cancelar(int id)
    {
        try
        {
            await _reservas.CancelarAsync(User.UsuarioId(), id);
            TempData["Ok"] = "Reserva cancelada.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Mis));
    }
}
