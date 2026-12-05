using Reservas.Application.Abstractions;
using Reservas.Application.Notificaciones;
using Reservas.Domain.Entities;

namespace Reservas.Application.Reservaciones;

/// <summary>Panel del propietario/administrador: ocupación del día y respuesta a las reservas de sus restaurantes.</summary>
public class GestionReservasService
{
    private readonly IRestauranteRepositorio _restaurantes;
    private readonly IReservaRepositorio _reservas;
    private readonly IUnitOfWork _uow;
    private readonly NotificacionesService _notificaciones;
    private readonly INotificadorReservas _notificador;
    private readonly TimeProvider _reloj;

    public GestionReservasService(IRestauranteRepositorio restaurantes, IReservaRepositorio reservas, IUnitOfWork uow,
        NotificacionesService notificaciones, INotificadorReservas notificador, TimeProvider reloj)
    {
        _restaurantes = restaurantes;
        _reservas = reservas;
        _uow = uow;
        _notificaciones = notificaciones;
        _notificador = notificador;
        _reloj = reloj;
    }

    public async Task<DashboardDto> PanelAsync(Actor actor, CancellationToken ct = default)
    {
        var ids = await _restaurantes.IdsAsync(actor.EsAdministrador ? null : actor.Id, ct);
        var hoy = DateOnly.FromDateTime(_reloj.GetLocalNow().DateTime);

        var delDia = (await _reservas.DelDiaAsync(ids, hoy, ct)).OrderBy(r => r.Hora).ToList();
        var totalMesas = await _restaurantes.ContarMesasActivasAsync(ids, ct);
        var ocupadas = delDia
            .Where(r => r.Estado is EstadoReserva.Aprobada or EstadoReserva.EnMesa)
            .Select(r => r.MesaId).Distinct().Count();

        return new DashboardDto(delDia.Select(ReservaDto.Desde).ToList(), await _reservas.ContarPendientesAsync(ids, ct), totalMesas, ocupadas);
    }

    public Task AprobarAsync(Actor actor, int reservaId, CancellationToken ct = default)
        => ResponderAsync(actor, reservaId, (r, a) => r.Aprobar(a), true, ct);

    public Task RechazarAsync(Actor actor, int reservaId, string? motivo, CancellationToken ct = default)
        => ResponderAsync(actor, reservaId, (r, a) => r.Rechazar(a, motivo), true, ct);

    /// <summary>El cliente llegó y fue sentado.</summary>
    public Task MarcarEnMesaAsync(Actor actor, int reservaId, CancellationToken ct = default)
        => ResponderAsync(actor, reservaId, (r, a) => r.MarcarEnMesa(a), false, ct);

    /// <summary>El servicio terminó con normalidad.</summary>
    public Task CompletarAsync(Actor actor, int reservaId, CancellationToken ct = default)
        => ResponderAsync(actor, reservaId, (r, a) => r.Completar(a), false, ct);

    /// <summary>El cliente nunca llegó.</summary>
    public Task MarcarNoShowAsync(Actor actor, int reservaId, CancellationToken ct = default)
        => ResponderAsync(actor, reservaId, (r, a) => r.MarcarNoShow(a), false, ct);

    private async Task ResponderAsync(Actor actor, int reservaId, Action<Reserva, int> accion,
        bool avisarPorCorreo, CancellationToken ct)
    {
        var reserva = await _reservas.ObtenerConDetalleAsync(reservaId, ct);
        // Si el restaurante es de otro propietario se responde "no encontrada" (no se revela que existe).
        if (reserva is null || (!actor.EsAdministrador && reserva.Restaurante?.PerteneceA(actor.Id) != true))
            throw new KeyNotFoundException("Reserva no encontrada.");

        accion(reserva, actor.Id);
        await _uow.GuardarCambiosAsync(ct);
        await _notificador.EstadoCambiadoAsync(reserva.Id, reserva.RestauranteId, reserva.Estado);

        // HU-22: aprobada/rechazada → correo al cliente (si falla, queda registrado y la respuesta no se pierde).
        if (avisarPorCorreo) await _notificaciones.RespuestaAsync(reserva, ct);
    }
}
