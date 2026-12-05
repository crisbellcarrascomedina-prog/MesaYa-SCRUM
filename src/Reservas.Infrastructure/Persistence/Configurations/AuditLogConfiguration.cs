using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs");
        b.HasKey(x => x.Id);
        b.Property(x => x.UsuarioNombre).IsRequired().HasMaxLength(120);
        b.Property(x => x.Accion).IsRequired().HasMaxLength(40);
        b.Property(x => x.Entidad).IsRequired().HasMaxLength(60);
        b.Property(x => x.EntidadId).HasMaxLength(40);
        b.Property(x => x.Campo).HasMaxLength(80);
        b.Property(x => x.ValorAnterior).HasMaxLength(2000);
        b.Property(x => x.ValorNuevo).HasMaxLength(2000);
        b.HasIndex(x => x.FechaUtc);
        b.HasIndex(x => x.Entidad);
    }
}
