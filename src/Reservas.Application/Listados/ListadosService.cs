using Reservas.Application.Abstractions;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Domain.Entities;

namespace Reservas.Application.Listados;

/// <summary>Listados con búsqueda y paginación. Normaliza los parámetros que llegan de la URL.</summary>
public class ListadosService
{
    public const int TamanoPorDefecto = 10;
    public const int TamanoMaximo = 100;

    private readonly IListadosRepositorio _repositorio;
    private readonly IRestauranteRepositorio _restaurantes;

    public ListadosService(IListadosRepositorio repositorio, IRestauranteRepositorio restaurantes)
    {
        _repositorio = repositorio;
        _restaurantes = restaurantes;
    }

    public Task<Pagina<RestauranteResumenDto>> RestaurantesAsync(string? texto, int? pagina, int? tamano = null, CancellationToken ct = default)
        => _repositorio.BuscarRestaurantesAsync(Limpiar(texto), NormalizarPagina(pagina), NormalizarTamano(tamano ?? 9), ct);

    /// <summary>Reservas que gestiona el actor: las de sus restaurantes (o todas si es administrador del sistema).</summary>
    public async Task<Pagina<ReservaDto>> ReservasGestionAsync(Actor actor, EstadoReserva? estado, DateOnly? fecha, string? texto,
        int? pagina, int? tamano = null, CancellationToken ct = default)
    {
        var ids = await _restaurantes.IdsAsync(actor.EsAdministrador ? null : actor.Id, ct);
        return await _repositorio.BuscarReservasGestionAsync(ids, estado, fecha, Limpiar(texto),
            NormalizarPagina(pagina), NormalizarTamano(tamano), ct);
    }

    /// <summary>Registro de correos: el administrador ve todos; el propietario, los de reservas de sus restaurantes.</summary>
    public async Task<Pagina<NotificacionDto>> NotificacionesAsync(Actor actor, EstadoEnvio? estado, string? texto, int? pagina,
        int? tamano = null, CancellationToken ct = default)
    {
        IReadOnlyList<int>? ids = actor.EsAdministrador ? null : await _restaurantes.IdsAsync(actor.Id, ct);
        return await _repositorio.BuscarNotificacionesAsync(ids, estado, Limpiar(texto), NormalizarPagina(pagina), NormalizarTamano(tamano ?? 15), ct);
    }

    public Task<Pagina<ReservaDto>> MisReservasAsync(int clienteId, int? pagina, int? tamano = null, CancellationToken ct = default)
        => _repositorio.BuscarReservasDeClienteAsync(clienteId, NormalizarPagina(pagina), NormalizarTamano(tamano), ct);

    /// <summary>Bitácora entre dos días calendario (hora local del servidor). Si el período llega invertido se corrige.</summary>
    public Task<Pagina<AuditLogDto>> AuditoriaAsync(DateOnly desde, DateOnly hasta, string? texto, int? pagina,
        int? tamano = null, CancellationToken ct = default)
    {
        if (hasta < desde) (desde, hasta) = (hasta, desde);

        var desdeUtc = DateTime.SpecifyKind(desde.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
        var hastaUtc = DateTime.SpecifyKind(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
        return _repositorio.BuscarAuditoriaAsync(desdeUtc, hastaUtc, Limpiar(texto), NormalizarPagina(pagina), NormalizarTamano(tamano ?? 25), ct);
    }

    public static int NormalizarPagina(int? pagina) => (pagina is null or < 1) ? 1 : pagina.Value;

    public static int NormalizarTamano(int? tamano)
        => (tamano is null or < 1) ? TamanoPorDefecto : Math.Min(tamano.Value, TamanoMaximo);

    public static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
