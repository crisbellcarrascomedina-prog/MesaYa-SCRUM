namespace Reservas.Application.Listados;

/// <summary>Fila de la bitácora de auditoría.</summary>
public sealed record AuditLogDto(int Id, DateTime FechaUtc, string Usuario, string Accion, string Entidad,
    string? EntidadId, string? Campo, string? ValorAnterior, string? ValorNuevo)
{
    public DateTime FechaLocal => DateTime.SpecifyKind(FechaUtc, DateTimeKind.Utc).ToLocalTime();
}
