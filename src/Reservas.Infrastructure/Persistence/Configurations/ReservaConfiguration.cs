using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence.Configurations;

public class ReservaConfiguration : IEntityTypeConfiguration<Reserva>
{
    public void Configure(EntityTypeBuilder<Reserva> b)
    {
        b.ToTable("Reservas");
        b.HasKey(x => x.Id);
        b.Property(x => x.Fecha).HasColumnType("date");
        b.Property(x => x.Hora).HasColumnType("time(0)");
        b.Property(x => x.Comentarios).HasMaxLength(500);
        b.Property(x => x.MotivoRechazo).HasMaxLength(500);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);

        // Restrict (y no Cascade) hacia Restaurante: evita dos rutas de borrado en cascada hacia Reservas
        // (directa e indirecta Restaurante -> Mesa -> Reserva), que SQL Server no permite.
        b.HasOne(x => x.Restaurante).WithMany().HasForeignKey(x => x.RestauranteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Mesa).WithMany().HasForeignKey(x => x.MesaId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.RespondidoPor).WithMany().HasForeignKey(x => x.RespondidoPorId).OnDelete(DeleteBehavior.Restrict);

        // Última línea de defensa contra la doble reserva: índice único FILTRADO (solo reservas activas).
        b.HasIndex(x => new { x.MesaId, x.Fecha, x.Hora })
            .HasDatabaseName("UX_Reservas_Mesa_Fecha_Hora_Activa")
            .IsUnique()
            .HasFilter("[Estado] IN (N'Pendiente', N'Aprobada', N'EnMesa')");

        b.HasIndex(x => new { x.RestauranteId, x.Fecha });
        b.HasIndex(x => x.ClienteId);
    }
}
