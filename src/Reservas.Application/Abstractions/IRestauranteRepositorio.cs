using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

public interface IRestauranteRepositorio
{
    /// <summary>Con seguimiento de cambios y con sus mesas (para editarlo).</summary>
    Task<Restaurante?> ObtenerConMesasAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Restaurante>> ListarDePropietarioAsync(int propietarioId, CancellationToken ct = default);

    /// <summary>Ids de los restaurantes de un propietario; con null devuelve todos (el administrador del sistema).</summary>
    Task<IReadOnlyList<int>> IdsAsync(int? propietarioId, CancellationToken ct = default);

    Task<int> ContarMesasActivasAsync(IReadOnlyCollection<int> restauranteIds, CancellationToken ct = default);

    Task AgregarAsync(Restaurante restaurante, CancellationToken ct = default);
}
