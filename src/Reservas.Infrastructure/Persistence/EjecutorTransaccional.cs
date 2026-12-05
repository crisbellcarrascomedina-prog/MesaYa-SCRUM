using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Domain.Common;

namespace Reservas.Infrastructure.Persistence;

/// <summary>
/// Transacción Serializable + estrategia de reintentos de EF (deadlocks y fallos transitorios) + reintento propio
/// cuando el índice único filtrado detecta que otra solicitud tomó la misma mesa y hora. En cada reintento la
/// disponibilidad se vuelve a leer, así que la segunda vez ya ve la mesa ocupada y elige otra o responde conflicto.
/// </summary>
public sealed class EjecutorTransaccional : IEjecutorTransaccional
{
    private const int MaxIntentos = 3;
    private readonly AppDbContext _db;

    public EjecutorTransaccional(AppDbContext db) => _db = db;

    public async Task<T> EjecutarSerializableAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct = default)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                var estrategia = _db.Database.CreateExecutionStrategy();
                return await estrategia.ExecuteAsync(async () =>
                {
                    await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    try
                    {
                        var resultado = await operacion(ct);
                        await tx.CommitAsync(ct);
                        return resultado;
                    }
                    catch
                    {
                        // Descarta lo pendiente en memoria; al salir sin commit la transacción se revierte.
                        _db.ChangeTracker.Clear();
                        throw;
                    }
                });
            }
            catch (DbUpdateException ex) when (EsDuplicado(ex))
            {
                _db.ChangeTracker.Clear();
                if (intento >= MaxIntentos)
                    throw new ConflictoException("La mesa seleccionada ya fue reservada por otro cliente. Intente con otro horario.");
            }
        }
    }

    /// <summary>2601 / 2627: violación de índice único o de clave única en SQL Server.</summary>
    private static bool EsDuplicado(Exception ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
            if (e is SqlException sql && (sql.Number == 2601 || sql.Number == 2627)) return true;
        return false;
    }
}
