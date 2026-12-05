using Reservas.Domain.Entities;

namespace Reservas.Application.Reservaciones;

public sealed record ReservaDto(int Id, int RestauranteId, string Restaurante, string? Mesa, DateOnly Fecha, TimeSpan Hora,
    int NumeroPersonas, string? Comentarios, string? MotivoRechazo, EstadoReserva Estado, string? ClienteNombre,
    string? ClienteEmail, string? RespondidoPor, DateTime? FechaRespuestaUtc)
{
    public bool Cancelable => Estado is EstadoReserva.Pendiente or EstadoReserva.Aprobada;

    public DateTime? FechaRespuestaLocal => FechaRespuestaUtc is null
        ? null
        : DateTime.SpecifyKind(FechaRespuestaUtc.Value, DateTimeKind.Utc).ToLocalTime();

    /// <summary>Requiere que la reserva tenga cargados restaurante, mesa, cliente y quien respondió.</summary>
    public static ReservaDto Desde(Reserva r) => new(r.Id, r.RestauranteId, r.Restaurante?.Nombre ?? string.Empty, r.Mesa?.Numero,
        r.Fecha, r.Hora, r.NumeroPersonas, r.Comentarios, r.MotivoRechazo, r.Estado, r.Cliente?.NombreCompleto, r.Cliente?.Email,
        r.RespondidoPor?.NombreCompleto, r.FechaRespuestaUtc);
}

public sealed record DashboardDto(IReadOnlyList<ReservaDto> ReservasHoy, int PendientesTotal, int TotalMesas, int MesasOcupadasHoy)
{
    public double PorcentajeOcupacion => TotalMesas == 0 ? 0 : Math.Round(MesasOcupadasHoy * 100.0 / TotalMesas, 1);
}
