using Reservas.Application.Abstractions;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Application.Restaurantes;

/// <summary>Perfil del restaurante y gestión de sus mesas. Un propietario solo toca lo suyo; el administrador, todo.</summary>
public class RestauranteService
{
    private readonly IRestauranteRepositorio _restaurantes;
    private readonly IReservaRepositorio _reservas;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _reloj;

    public RestauranteService(IRestauranteRepositorio restaurantes, IReservaRepositorio reservas, IUnitOfWork uow, TimeProvider reloj)
    {
        _restaurantes = restaurantes;
        _reservas = reservas;
        _uow = uow;
        _reloj = reloj;
    }

    /// <summary>Detalle público (menú, horario y mesas).</summary>
    public async Task<RestauranteDto> ObtenerAsync(int id, CancellationToken ct = default)
        => RestauranteDto.Desde(await Cargar(id, ct));

    /// <summary>Detalle para editar: exige ser el propietario (o administrador del sistema).</summary>
    public async Task<RestauranteDto> ObtenerPropioAsync(int id, Actor actor, CancellationToken ct = default)
        => RestauranteDto.Desde(await CargarPropio(id, actor, ct));

    public async Task<IReadOnlyList<RestauranteDto>> MisRestaurantesAsync(Actor actor, CancellationToken ct = default)
    {
        var lista = actor.EsAdministrador
            ? await CargarTodosAsync(ct)
            : await _restaurantes.ListarDePropietarioAsync(actor.Id, ct);
        return lista.Select(RestauranteDto.Desde).ToList();
    }

    public async Task<RestauranteDto> CrearAsync(Actor actor, RestauranteDatos d, CancellationToken ct = default)
    {
        var restaurante = new Restaurante(actor.Id, d.Nombre, d.Direccion, d.HoraApertura, d.HoraCierre,
            d.DuracionReservaMinutos, d.Descripcion, d.Telefono, d.Menu);
        await _restaurantes.AgregarAsync(restaurante, ct);
        await _uow.GuardarCambiosAsync(ct);
        return RestauranteDto.Desde(restaurante);
    }

    public async Task<RestauranteDto> ActualizarAsync(int id, Actor actor, RestauranteDatos d, CancellationToken ct = default)
    {
        var restaurante = await CargarPropio(id, actor, ct);
        restaurante.Actualizar(d.Nombre, d.Direccion, d.HoraApertura, d.HoraCierre, d.DuracionReservaMinutos,
            d.Descripcion, d.Telefono, d.Menu);
        await _uow.GuardarCambiosAsync(ct);
        return RestauranteDto.Desde(restaurante);
    }

    public async Task<MesaDto> AgregarMesaAsync(int restauranteId, Actor actor, string numero, int capacidad, CancellationToken ct = default)
    {
        var restaurante = await CargarPropio(restauranteId, actor, ct);
        var mesa = restaurante.AgregarMesa(numero, capacidad);
        await _uow.GuardarCambiosAsync(ct);
        return MesaDto.Desde(mesa);
    }

    public async Task CambiarEstadoMesaAsync(int restauranteId, int mesaId, Actor actor, bool activa, CancellationToken ct = default)
    {
        var restaurante = await CargarPropio(restauranteId, actor, ct);
        var mesa = restaurante.ObtenerMesa(mesaId);
        if (activa) mesa.Activar(); else mesa.Desactivar();
        await _uow.GuardarCambiosAsync(ct);
    }

    /// <summary>No permite eliminar una mesa con reservas activas de hoy en adelante (se puede desactivar en su lugar).</summary>
    public async Task EliminarMesaAsync(int restauranteId, int mesaId, Actor actor, CancellationToken ct = default)
    {
        var restaurante = await CargarPropio(restauranteId, actor, ct);
        restaurante.ObtenerMesa(mesaId);

        var hoy = DateOnly.FromDateTime(_reloj.GetLocalNow().DateTime);
        if (await _reservas.HayReservasActivasEnMesaAsync(mesaId, hoy, ct))
            throw new DomainException("La mesa tiene reservas activas. Desactívela o espere a que terminen.");

        restaurante.QuitarMesa(mesaId);
        await _uow.GuardarCambiosAsync(ct);
    }

    private async Task<IReadOnlyList<Restaurante>> CargarTodosAsync(CancellationToken ct)
    {
        var ids = await _restaurantes.IdsAsync(null, ct);
        var lista = new List<Restaurante>();
        foreach (var id in ids)
        {
            var r = await _restaurantes.ObtenerConMesasAsync(id, ct);
            if (r is not null) lista.Add(r);
        }
        return lista;
    }

    private async Task<Restaurante> Cargar(int id, CancellationToken ct)
        => await _restaurantes.ObtenerConMesasAsync(id, ct) ?? throw new KeyNotFoundException($"Restaurante {id} no encontrado.");

    /// <summary>Si el restaurante es de otro propietario se responde "no encontrado" (no se revela que existe).</summary>
    private async Task<Restaurante> CargarPropio(int id, Actor actor, CancellationToken ct)
    {
        var restaurante = await Cargar(id, ct);
        if (!actor.EsAdministrador && !restaurante.PerteneceA(actor.Id))
            throw new KeyNotFoundException($"Restaurante {id} no encontrado.");
        return restaurante;
    }
}
