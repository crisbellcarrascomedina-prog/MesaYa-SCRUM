using Reservas.Application.Listados;
using Reservas.Application.Reservaciones;
using Reservas.Application.Notificaciones;
using Reservas.Application.Restaurantes;
using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

/// <summary>Consultas de lectura con búsqueda y paginación para las pantallas de listado.</summary>
public interface IListadosRepositorio
{
    Task<Pagina<RestauranteResumenDto>> BuscarRestaurantesAsync(string? texto, int pagina, int tamano, CancellationToken ct = default);

    /// <summary>Reservas de los restaurantes indicados, con filtros opcionales de estado, día y texto (cliente o restaurante).</summary>
    Task<Pagina<ReservaDto>> BuscarReservasGestionAsync(IReadOnlyCollection<int> restauranteIds, EstadoReserva? estado, DateOnly? fecha,
        string? texto, int pagina, int tamano, CancellationToken ct = default);

    Task<Pagina<ReservaDto>> BuscarReservasDeClienteAsync(int clienteId, int pagina, int tamano, CancellationToken ct = default);

    /// <summary>Bitácora entre dos instantes UTC [desde, hasta); el texto busca por usuario, acción, entidad o campo.</summary>
    Task<Pagina<AuditLogDto>> BuscarAuditoriaAsync(DateTime desdeUtc, DateTime hastaUtc, string? texto, int pagina, int tamano,
        CancellationToken ct = default);

    /// <summary>
    /// Registro de correos. <paramref name="restauranteIds"/> limita a los correos de reservas de esos restaurantes
    /// (propietario); con null se ven todos (administrador del sistema).
    /// </summary>
    Task<Pagina<NotificacionDto>> BuscarNotificacionesAsync(IReadOnlyCollection<int>? restauranteIds, EstadoEnvio? estado, string? texto,
        int pagina, int tamano, CancellationToken ct = default);
}
