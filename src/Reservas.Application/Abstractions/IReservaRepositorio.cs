using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

public interface IReservaRepositorio
{
    /// <summary>Con seguimiento de cambios y con restaurante, mesa, cliente y quien respondió.</summary>
    Task<Reserva?> ObtenerConDetalleAsync(int id, CancellationToken ct = default);

    /// <summary>Reservas que ocupan mesa (Pendiente/Aprobada/EnMesa) de un restaurante en un día.</summary>
    Task<IReadOnlyList<Reserva>> ActivasDelDiaAsync(int restauranteId, DateOnly fecha, CancellationToken ct = default);

    Task<IReadOnlyList<Reserva>> DelDiaAsync(IReadOnlyCollection<int> restauranteIds, DateOnly fecha, CancellationToken ct = default);

    Task<int> ContarPendientesAsync(IReadOnlyCollection<int> restauranteIds, CancellationToken ct = default);

    /// <summary>
    /// Reservas Aprobadas sin recordatorio cuya fecha está entre los días indicados (con seguimiento de cambios y con
    /// restaurante, mesa, cliente y propietario). El filtro fino por hora lo hace el servicio.
    /// </summary>
    Task<IReadOnlyList<Reserva>> PendientesDeRecordatorioAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    Task<bool> HayReservasActivasEnMesaAsync(int mesaId, DateOnly desde, CancellationToken ct = default);

    Task AgregarAsync(Reserva reserva, CancellationToken ct = default);
}
