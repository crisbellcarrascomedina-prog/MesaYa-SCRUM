using Microsoft.EntityFrameworkCore;

namespace Reservas.Infrastructure.Persistence;

/// <summary>
/// Cambios de esquema para bases creadas con versiones anteriores (EnsureCreated no altera tablas existentes).
/// Cada sentencia es idempotente: se puede ejecutar en cada arranque. Si el proyecto usa migraciones de EF Core,
/// este paso no se ejecuta (la migración hace el trabajo).
/// </summary>
public static class ActualizacionEsquema
{
    public static async Task AplicarAsync(AppDbContext db)
    {
        // HU-22: marca de «recordatorio enviado» en cada reserva.
        await db.Database.ExecuteSqlRawAsync(
            "IF COL_LENGTH('Reservas', 'RecordatorioEnviadoUtc') IS NULL ALTER TABLE [Reservas] ADD [RecordatorioEnviadoUtc] datetime2 NULL;");

        // HU-22: registro de los correos enviados.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'[Notificaciones]', N'U') IS NULL
            BEGIN
                CREATE TABLE [Notificaciones] (
                    [Id] int NOT NULL IDENTITY(1,1),
                    [Tipo] nvarchar(40) NOT NULL,
                    [Destinatario] nvarchar(120) NOT NULL,
                    [Asunto] nvarchar(200) NOT NULL,
                    [Estado] nvarchar(20) NOT NULL,
                    [Error] nvarchar(500) NULL,
                    [ReservaId] int NULL,
                    [CreadoUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_Notificaciones] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_Notificaciones_Reservas_ReservaId] FOREIGN KEY ([ReservaId]) REFERENCES [Reservas] ([Id]) ON DELETE SET NULL
                );
                CREATE INDEX [IX_Notificaciones_CreadoUtc] ON [Notificaciones] ([CreadoUtc]);
                CREATE INDEX [IX_Notificaciones_ReservaId] ON [Notificaciones] ([ReservaId]);
            END
            """);
    }
}
