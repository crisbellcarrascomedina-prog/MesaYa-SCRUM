using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class ReservaRepositorio : IReservaRepositorio
{
    private readonly AppDbContext _db;
    public ReservaRepositorio(AppDbContext db) => _db = db;

    public Task<Reserva?> ObtenerConDetalleAsync(int id, CancellationToken ct = default)
        => _db.Reservas
            .Include(r => r.Restaurante).ThenInclude(x => x!.Propietario)
            .Include(r => r.Mesa).Include(r => r.Cliente).Include(r => r.RespondidoPor)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<Reserva>> ActivasDelDiaAsync(int restauranteId, DateOnly fecha, CancellationToken ct = default)
    {
        var activos = Reserva.EstadosActivos;
        return await _db.Reservas.AsNoTracking()
            .Where(r => r.RestauranteId == restauranteId && r.Fecha == fecha && activos.Contains(r.Estado))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Reserva>> DelDiaAsync(IReadOnlyCollection<int> restauranteIds, DateOnly fecha, CancellationToken ct = default)
    {
        var ids = restauranteIds.ToList();
        return await _db.Reservas.AsNoTracking()
            .Include(r => r.Restaurante).Include(r => r.Mesa).Include(r => r.Cliente).Include(r => r.RespondidoPor)
            .Where(r => ids.Contains(r.RestauranteId) && r.Fecha == fecha)
            .ToListAsync(ct);
    }

    public Task<int> ContarPendientesAsync(IReadOnlyCollection<int> restauranteIds, CancellationToken ct = default)
    {
        var ids = restauranteIds.ToList();
        return _db.Reservas.CountAsync(r => ids.Contains(r.RestauranteId) && r.Estado == EstadoReserva.Pendiente, ct);
    }

    public async Task<IReadOnlyList<Reserva>> PendientesDeRecordatorioAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        => await _db.Reservas
            .Include(r => r.Restaurante).ThenInclude(x => x!.Propietario)
            .Include(r => r.Mesa).Include(r => r.Cliente)
            .Where(r => r.Estado == EstadoReserva.Aprobada && r.RecordatorioEnviadoUtc == null && r.Fecha >= desde && r.Fecha <= hasta)
            .ToListAsync(ct);

    public Task<bool> HayReservasActivasEnMesaAsync(int mesaId, DateOnly desde, CancellationToken ct = default)
    {
        var activos = Reserva.EstadosActivos;
        return _db.Reservas.AnyAsync(r => r.MesaId == mesaId && r.Fecha >= desde && activos.Contains(r.Estado), ct);
    }

    public async Task AgregarAsync(Reserva reserva, CancellationToken ct = default)
        => await _db.Reservas.AddAsync(reserva, ct);
}
