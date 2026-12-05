using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application;
using Reservas.Application.Restaurantes;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Web.Models;
using Reservas.Web.Seguridad;

namespace Reservas.Web.Controllers;

/// <summary>Perfil público del restaurante y, para su propietario, edición del perfil y de las mesas.</summary>
public class RestaurantesController : Controller
{
    private readonly RestauranteService _restaurantes;

    public RestaurantesController(RestauranteService restaurantes) => _restaurantes = restaurantes;

    [AllowAnonymous]
    public async Task<IActionResult> Detalle(int id)
    {
        try { return View(await _restaurantes.ObtenerAsync(id)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [Authorize(Policy = Permisos.RestaurantesEditar)]
    public async Task<IActionResult> Mis() => View(await _restaurantes.MisRestaurantesAsync(User.ComoActor()));

    [HttpGet]
    [Authorize(Policy = Permisos.RestaurantesCrear)]
    public IActionResult Crear() => View("Form", new RestauranteFormViewModel());

    [HttpPost]
    [Authorize(Policy = Permisos.RestaurantesCrear)]
    public async Task<IActionResult> Crear(RestauranteFormViewModel model)
    {
        if (!TryDatos(model, out var datos)) return View("Form", model);

        try
        {
            var creado = await _restaurantes.CrearAsync(User.ComoActor(), datos);
            TempData["Ok"] = $"Restaurante '{creado.Nombre}' creado. Ahora agregue sus mesas.";
            return RedirectToAction(nameof(Mesas), new { id = creado.Id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [HttpGet]
    [Authorize(Policy = Permisos.RestaurantesEditar)]
    public async Task<IActionResult> Editar(int id)
    {
        try
        {
            var r = await _restaurantes.ObtenerPropioAsync(id, User.ComoActor());
            return View("Form", new RestauranteFormViewModel
            {
                Id = r.Id, Nombre = r.Nombre, Descripcion = r.Descripcion, Direccion = r.Direccion, Telefono = r.Telefono,
                Menu = r.Menu, HoraApertura = r.HoraApertura.ToString(@"hh\:mm"), HoraCierre = r.HoraCierre.ToString(@"hh\:mm"),
                DuracionReservaMinutos = r.DuracionReservaMinutos
            });
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    [Authorize(Policy = Permisos.RestaurantesEditar)]
    public async Task<IActionResult> Editar(int id, RestauranteFormViewModel model)
    {
        model.Id = id;
        if (!TryDatos(model, out var datos)) return View("Form", model);

        try
        {
            var r = await _restaurantes.ActualizarAsync(id, User.ComoActor(), datos);
            TempData["Ok"] = $"Restaurante '{r.Nombre}' actualizado.";
            return RedirectToAction(nameof(Mis));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [Authorize(Policy = Permisos.MesasVer)]
    public async Task<IActionResult> Mesas(int id)
    {
        try { return View(new MesasViewModel { Restaurante = await _restaurantes.ObtenerPropioAsync(id, User.ComoActor()) }); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    [Authorize(Policy = Permisos.MesasEditar)]
    public async Task<IActionResult> AgregarMesa(int id, MesaFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Mesas), new { id });
        }

        return await Ejecutar(id, async actor =>
        {
            await _restaurantes.AgregarMesaAsync(id, actor, model.Numero, model.Capacidad);
            return $"Mesa '{model.Numero.Trim()}' agregada.";
        });
    }

    [HttpPost]
    [Authorize(Policy = Permisos.MesasEditar)]
    public Task<IActionResult> CambiarEstadoMesa(int id, int mesaId, bool activa)
        => Ejecutar(id, async actor =>
        {
            await _restaurantes.CambiarEstadoMesaAsync(id, mesaId, actor, activa);
            return activa ? "Mesa activada." : "Mesa desactivada.";
        });

    [HttpPost]
    [Authorize(Policy = Permisos.MesasEditar)]
    public Task<IActionResult> EliminarMesa(int id, int mesaId)
        => Ejecutar(id, async actor =>
        {
            await _restaurantes.EliminarMesaAsync(id, mesaId, actor);
            return "Mesa eliminada.";
        });

    private async Task<IActionResult> Ejecutar(int restauranteId, Func<Actor, Task<string>> accion)
    {
        try { TempData["Ok"] = await accion(User.ComoActor()); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Mesas), new { id = restauranteId });
    }

    private bool TryDatos(RestauranteFormViewModel model, out RestauranteDatos datos)
    {
        datos = null!;
        if (!ModelState.IsValid) return false;

        if (!TimeSpan.TryParseExact(model.HoraApertura, @"hh\:mm", CultureInfo.InvariantCulture, out var apertura))
            ModelState.AddModelError(nameof(model.HoraApertura), "La hora de apertura no es válida.");
        if (!TimeSpan.TryParseExact(model.HoraCierre, @"hh\:mm", CultureInfo.InvariantCulture, out var cierre))
            ModelState.AddModelError(nameof(model.HoraCierre), "La hora de cierre no es válida.");
        if (!ModelState.IsValid) return false;

        datos = new RestauranteDatos(model.Nombre, model.Direccion, apertura, cierre, model.DuracionReservaMinutos,
            model.Descripcion, model.Telefono, model.Menu);
        return true;
    }
}
