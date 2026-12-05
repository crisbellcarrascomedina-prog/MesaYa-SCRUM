using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence.Configurations;

public class NotificacionCorreoConfiguration : IEntityTypeConfiguration<NotificacionCorreo>
{
    public void Configure(EntityTypeBuilder<NotificacionCorreo> b)
    {
        b.ToTable("Notificaciones");
        b.HasKey(x => x.Id);
        b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Destinatario).IsRequired().HasMaxLength(120);
        b.Property(x => x.Asunto).IsRequired().HasMaxLength(200);
        b.Property(x => x.Error).HasMaxLength(500);

        // Si se borra la reserva el registro del correo se conserva.
        b.HasOne(x => x.Reserva).WithMany().HasForeignKey(x => x.ReservaId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.CreadoUtc);
        b.HasIndex(x => x.ReservaId);
    }
}
