using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Contracts;
using Reservas.Api.Seguridad;
using Reservas.Application.Listados;
using Reservas.Application.Restaurantes;
using Reservas.Application.Seguridad;
using Reservas.Domain.Common;

namespace Reservas.Api.Controllers;

/// <summary>Catálogo público de restaurantes y, para el propietario, gestión de su perfil y sus mesas.</summary>
[ApiController]
[Route("api/restaurantes")]
public class RestaurantesController : ControllerBase
{
    private readonly RestauranteService _restaurantes;
    private readonly ListadosService _listados;

    public RestaurantesController(RestauranteService restaurantes, ListadosService listados)
    {
        _restaurantes = restaurantes;
        _listados = listados;
    }

    /// <summary>Catálogo paginado con búsqueda por nombre, dirección o descripción. Público.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<Pagina<RestauranteResumenDto>>> Listar(string? texto, int? pagina, int? tamano, CancellationToken ct)
        => Ok(await _listados.RestaurantesAsync(texto, pagina, tamano, ct));

    /// <summary>Restaurantes que administra la persona autenticada (todos, si es administrador del sistema).</summary>
    [HttpGet("mios")]
    [Authorize(Policy = Permisos.RestaurantesEditar)]
    public async Task<ActionResult<IReadOnlyList<RestauranteDto>>> Mios(CancellationToken ct)
        => Ok(await _restaurantes.MisRestaurantesAsync(User.ComoActor(), ct));

    /// <summary>Perfil, menú, horario y mesas de un restaurante. Público.</summary>
    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RestauranteDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _restaurantes.ObtenerAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Permisos.RestaurantesCrear)]
    [ProducesResponseType(typeof(RestauranteDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<RestauranteDto>> Crear(RestauranteSolicitud solicitud, CancellationToken ct)
    {
        var creado = await _restaurantes.CrearAsync(User.ComoActor(), ADatos(solicitud), ct);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Permisos.RestaurantesEditar)]
    public async Task<ActionResult<RestauranteDto>> Actualizar(int id, RestauranteSolicitud solicitud, CancellationToken ct)
        => Ok(await _restaurantes.ActualizarAsync(id, User.ComoActor(), ADatos(solicitud), ct));

    [HttpGet("{id:int}/mesas")]
    [Authorize(Policy = Permisos.MesasVer)]
    public async Task<ActionResult<IReadOnlyList<MesaDto>>> Mesas(int id, CancellationToken ct)
        => Ok((await _restaurantes.ObtenerPropioAsync(id, User.ComoActor(), ct)).Mesas);

    [HttpPost("{id:int}/mesas")]
    [Authorize(Policy = Permisos.MesasEditar)]
    [ProducesResponseType(typeof(MesaDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MesaDto>> AgregarMesa(int id, MesaSolicitud solicitud, CancellationToken ct)
    {
        var mesa = await _restaurantes.AgregarMesaAsync(id, User.ComoActor(), solicitud.Numero, solicitud.Capacidad, ct);
        return CreatedAtAction(nameof(Mesas), new { id }, mesa);
    }

    [HttpPatch("{id:int}/mesas/{mesaId:int}/estado")]
    [Authorize(Policy = Permisos.MesasEditar)]
    public async Task<IActionResult> CambiarEstadoMesa(int id, int mesaId, EstadoSolicitud solicitud, CancellationToken ct)
    {
        await _restaurantes.CambiarEstadoMesaAsync(id, mesaId, User.ComoActor(), solicitud.Activo, ct);
        return NoContent();
    }

    /// <summary>No permite eliminar una mesa con reservas activas (se puede desactivar).</summary>
    [HttpDelete("{id:int}/mesas/{mesaId:int}")]
    [Authorize(Policy = Permisos.MesasEditar)]
    public async Task<IActionResult> EliminarMesa(int id, int mesaId, CancellationToken ct)
    {
        await _restaurantes.EliminarMesaAsync(id, mesaId, User.ComoActor(), ct);
        return NoContent();
    }

    private static RestauranteDatos ADatos(RestauranteSolicitud s)
    {
        if (!TimeSpan.TryParseExact(s.HoraApertura, @"hh\:mm", CultureInfo.InvariantCulture, out var apertura))
            throw new DomainException("La hora de apertura debe tener el formato HH:mm.");
        if (!TimeSpan.TryParseExact(s.HoraCierre, @"hh\:mm", CultureInfo.InvariantCulture, out var cierre))
            throw new DomainException("La hora de cierre debe tener el formato HH:mm.");
        return new RestauranteDatos(s.Nombre, s.Direccion, apertura, cierre, s.DuracionReservaMinutos, s.Descripcion, s.Telefono, s.Menu);
    }
}
