using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Reservas.Application.Abstractions;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence;

/// <summary>
/// Registra en AuditLogs, dentro del mismo SaveChanges, qué usuario creó, modificó (campo por campo)
/// o eliminó usuarios, restaurantes, mesas y reservas. Las operaciones sin sesión
/// (inicialización, bloqueos de cuenta) no se auditan aquí.
/// </summary>
public sealed class AuditoriaInterceptor : SaveChangesInterceptor
{
    private static readonly HashSet<string> Auditadas = new()
    {
        nameof(Usuario), nameof(Restaurante), nameof(Mesa), nameof(Reserva)
    };

    private static readonly HashSet<string> Ignoradas = new()
    {
        nameof(EntidadBase.CreadoUtc), nameof(Usuario.IntentosFallidos), nameof(Usuario.BloqueadoHastaUtc),
        nameof(Reserva.RecordatorioEnviadoUtc)
    };

    private static readonly HashSet<string> Sensibles = new() { nameof(Usuario.PasswordHash) };

    private readonly IUsuarioActual _usuario;

    public AuditoriaInterceptor(IUsuarioActual usuario) => _usuario = usuario;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null) Registrar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null) Registrar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Registrar(DbContext contexto)
    {
        if (_usuario.Id is null) return;

        contexto.ChangeTracker.DetectChanges();
        var ahora = DateTime.UtcNow;

        // Se materializa la lista porque abajo se agregan entidades al ChangeTracker.
        var entradas = contexto.ChangeTracker.Entries()
            .Where(e => Auditadas.Contains(e.Entity.GetType().Name)
                        && (e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted))
            .ToList();

        foreach (var entrada in entradas)
        {
            var entidad = entrada.Entity.GetType().Name;
            var id = IdDe(entrada);

            if (entrada.State == EntityState.Added)
            {
                contexto.Set<AuditLog>().Add(Nuevo(ahora, "Creado", entidad, id, null, null, Resumen(entrada, original: false)));
            }
            else if (entrada.State == EntityState.Deleted)
            {
                contexto.Set<AuditLog>().Add(Nuevo(ahora, "Eliminado", entidad, id, null, Resumen(entrada, original: true), null));
            }
            else
            {
                var cambios = entrada.Properties
                    .Where(p => p.IsModified
                                && !Ignoradas.Contains(p.Metadata.Name)
                                && !Equals(p.OriginalValue, p.CurrentValue))
                    .ToList();

                foreach (var cambio in cambios)
                {
                    contexto.Set<AuditLog>().Add(Nuevo(ahora, "Modificado", entidad, id, cambio.Metadata.Name,
                        Valor(cambio.Metadata.Name, cambio.OriginalValue), Valor(cambio.Metadata.Name, cambio.CurrentValue)));
                }
            }
        }
    }

    private AuditLog Nuevo(DateTime ahora, string accion, string entidad, string? id, string? campo, string? anterior, string? nuevo)
        => AuditLog.Crear(ahora, _usuario.Id, _usuario.Nombre, accion, entidad, id, campo, anterior, nuevo);

    /// <summary>Id real del registro; en altas aún es temporal (negativo), por eso se omite.</summary>
    private static string? IdDe(EntityEntry entrada)
    {
        var clave = entrada.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        return clave?.CurrentValue is int n && n > 0 ? n.ToString(CultureInfo.InvariantCulture) : null;
    }

    private static string? Valor(string campo, object? valor)
    {
        if (Sensibles.Contains(campo)) return "***";
        return valor switch
        {
            null => null,
            DateTime fecha => fecha.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            decimal numero => numero.ToString("0.##", CultureInfo.InvariantCulture),
            _ => valor.ToString()
        };
    }

    private static string Resumen(EntityEntry entrada, bool original)
    {
        var partes = entrada.Properties
            .Where(p => !p.Metadata.IsPrimaryKey()
                        && !Ignoradas.Contains(p.Metadata.Name)
                        && !Sensibles.Contains(p.Metadata.Name))
            .Select(p => new { p.Metadata.Name, Valor = original ? p.OriginalValue : p.CurrentValue })
            .Where(x => x.Valor is not null)
            .Take(6)
            .Select(x => x.Name + "=" + Valor(x.Name, x.Valor));
        return string.Join(", ", partes);
    }
}
