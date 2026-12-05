using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class RestauranteRepositorio : IRestauranteRepositorio
{
    private readonly AppDbContext _db;
    public RestauranteRepositorio(AppDbContext db) => _db = db;

    public Task<Restaurante?> ObtenerConMesasAsync(int id, CancellationToken ct = default)
        => _db.Restaurantes.Include(r => r.Mesas).FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<Restaurante>> ListarDePropietarioAsync(int propietarioId, CancellationToken ct = default)
        => await _db.Restaurantes.AsNoTracking().Include(r => r.Mesas)
            .Where(r => r.PropietarioId == propietarioId).OrderBy(r => r.Nombre).ToListAsync(ct);

    public async Task<IReadOnlyList<int>> IdsAsync(int? propietarioId, CancellationToken ct = default)
        => await _db.Restaurantes.AsNoTracking()
            .Where(r => propietarioId == null || r.PropietarioId == propietarioId)
            .Select(r => r.Id).ToListAsync(ct);

    public Task<int> ContarMesasActivasAsync(IReadOnlyCollection<int> restauranteIds, CancellationToken ct = default)
    {
        var ids = restauranteIds.ToList();
        return _db.Mesas.CountAsync(m => ids.Contains(m.RestauranteId) && m.Activa, ct);
    }

    public async Task AgregarAsync(Restaurante restaurante, CancellationToken ct = default)
        => await _db.Restaurantes.AddAsync(restaurante, ct);
}
