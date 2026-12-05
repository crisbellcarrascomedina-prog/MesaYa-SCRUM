using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence.Configurations;

public class RestauranteConfiguration : IEntityTypeConfiguration<Restaurante>
{
    public void Configure(EntityTypeBuilder<Restaurante> b)
    {
        b.ToTable("Restaurantes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Nombre).IsRequired().HasMaxLength(120);
        b.Property(x => x.Descripcion).HasMaxLength(500);
        b.Property(x => x.Direccion).IsRequired().HasMaxLength(200);
        b.Property(x => x.Telefono).HasMaxLength(30);
        b.Property(x => x.Menu).HasMaxLength(2000);

        b.HasOne(x => x.Propietario).WithMany().HasForeignKey(x => x.PropietarioId).OnDelete(DeleteBehavior.Restrict);

        // Las mesas se modifican solo por los métodos del dominio (campo _mesas).
        b.HasMany(x => x.Mesas).WithOne().HasForeignKey(m => m.RestauranteId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Mesas).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasIndex(x => x.Nombre);
    }
}

public class MesaConfiguration : IEntityTypeConfiguration<Mesa>
{
    public void Configure(EntityTypeBuilder<Mesa> b)
    {
        b.ToTable("Mesas");
        b.HasKey(x => x.Id);
        b.Property(x => x.Numero).IsRequired().HasMaxLength(20);
        b.HasIndex(x => new { x.RestauranteId, x.Numero }).IsUnique();
    }
}
