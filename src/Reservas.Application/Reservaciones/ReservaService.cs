using Reservas.Application.Abstractions;
using Reservas.Application.Notificaciones;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Application.Reservaciones;

/// <summary>Operaciones del cliente: reservar una mesa, ver y cancelar sus reservas.</summary>
public class ReservaService
{
    private readonly IRestauranteRepositorio _restaurantes;
    private readonly IReservaRepositorio _reservas;
    private readonly IEjecutorTransaccional _transaccion;
    private readonly IUnitOfWork _uow;
    private readonly INotificadorReservas _notificador;
    private readonly NotificacionesService _notificaciones;
    private readonly TimeProvider _reloj;

    public ReservaService(IRestauranteRepositorio restaurantes, IReservaRepositorio reservas, IEjecutorTransaccional transaccion,
        IUnitOfWork uow, INotificadorReservas notificador, NotificacionesService notificaciones, TimeProvider reloj)
    {
        _restaurantes = restaurantes;
        _reservas = reservas;
        _transaccion = transaccion;
        _uow = uow;
        _notificador = notificador;
        _notificaciones = notificaciones;
        _reloj = reloj;
    }

    /// <summary>
    /// Crea la reserva asignando la mesa libre más pequeña que alcance. La disponibilidad se lee y la reserva se guarda
    /// dentro de una transacción Serializable (ver <see cref="IEjecutorTransaccional"/>), con un índice único filtrado como
    /// última defensa en la base de datos.
    /// </summary>
    public async Task<ReservaDto> CrearAsync(int clienteId, int restauranteId, DateOnly fecha, TimeSpan hora, int numeroPersonas,
        string? comentarios, CancellationToken ct = default)
    {
        var restaurante = await _restaurantes.ObtenerConMesasAsync(restauranteId, ct)
            ?? throw new KeyNotFoundException("Restaurante no encontrado.");

        var ahora = _reloj.GetLocalNow().DateTime;
        if (fecha < DateOnly.FromDateTime(ahora)) throw new DomainException("La fecha no puede ser en el pasado.");
        if (fecha == DateOnly.FromDateTime(ahora) && hora < ahora.TimeOfDay) throw new DomainException("La hora ya pasó.");
        if (!restaurante.EstaDentroDelHorario(hora))
            throw new DomainException($"El horario del restaurante es de {restaurante.HoraApertura:hh\\:mm} a {restaurante.HoraCierre:hh\\:mm}.");

        var reservaId = await _transaccion.EjecutarSerializableAsync(async token =>
        {
            var activas = await _reservas.ActivasDelDiaAsync(restauranteId, fecha, token);
            var mesa = restaurante.BuscarMesaDisponible(hora, numeroPersonas, activas)
                ?? throw new ConflictoException("No hay mesas disponibles para la fecha, hora y número de personas seleccionados.");

            var reserva = new Reserva(restauranteId, mesa.Id, clienteId, fecha, hora, numeroPersonas, comentarios);
            await _reservas.AgregarAsync(reserva, token);
            await _uow.GuardarCambiosAsync(token);
            return reserva.Id;
        }, ct);

        await _notificador.NuevaReservaAsync(reservaId, restauranteId);

        var creada = await _reservas.ObtenerConDetalleAsync(reservaId, ct)
            ?? throw new InvalidOperationException("La reserva recién creada no se encontró.");
        // HU-22: correo de «solicitud recibida» al cliente y aviso al propietario (nunca lanza).
        await _notificaciones.SolicitudRecibidaAsync(creada, ct);
        return ReservaDto.Desde(creada);
    }

    /// <summary>El cliente solo puede cancelar sus propias reservas (pendientes o aprobadas).</summary>
    public async Task CancelarAsync(int clienteId, int reservaId, CancellationToken ct = default)
    {
        var reserva = await _reservas.ObtenerConDetalleAsync(reservaId, ct);
        if (reserva is null || reserva.ClienteId != clienteId) throw new KeyNotFoundException("Reserva no encontrada.");

        reserva.Cancelar();
        await _uow.GuardarCambiosAsync(ct);
        await _notificador.EstadoCambiadoAsync(reserva.Id, reserva.RestauranteId, reserva.Estado);
        await _notificaciones.CancelacionAsync(reserva, ct);
    }
}
