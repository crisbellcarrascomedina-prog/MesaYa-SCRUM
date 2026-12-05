using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence.Configurations;

public class PermisoConfiguration : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> b)
    {
        b.ToTable("Permisos");
        b.HasKey(x => x.Id);
        b.Property(x => x.Nombre).IsRequired().HasMaxLength(100);
        b.Property(x => x.Modulo).IsRequired().HasMaxLength(100);
        b.Property(x => x.Descripcion).HasMaxLength(200);
        b.HasIndex(x => x.Nombre).IsUnique();
    }
}

public class RolPermisoConfiguration : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> b)
    {
        b.ToTable("RolPermisos");
        b.HasKey(x => x.Id);
        b.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
        b.HasOne(x => x.Permiso).WithMany().HasForeignKey(x => x.PermisoId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.Rol, x.PermisoId }).IsUnique();
    }
}
