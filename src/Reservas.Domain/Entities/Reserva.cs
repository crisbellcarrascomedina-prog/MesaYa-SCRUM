using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Reserva de una mesa. Su ciclo de vida es una máquina de estados (ver métodos).</summary>
public class Reserva : EntidadBase
{
    public const int PersonasMaximo = 30;

    /// <summary>Estados que ocupan una mesa en su horario.</summary>
    public static readonly EstadoReserva[] EstadosActivos =
        { EstadoReserva.Pendiente, EstadoReserva.Aprobada, EstadoReserva.EnMesa };

    private Reserva() { }

    public Reserva(int restauranteId, int mesaId, int clienteId, DateOnly fecha, TimeSpan hora, int numeroPersonas, string? comentarios)
    {
        if (restauranteId <= 0) throw new DomainException("El restaurante no es válido.");
        if (mesaId <= 0) throw new DomainException("La mesa no es válida.");
        if (clienteId <= 0) throw new DomainException("El cliente no es válido.");
        if (hora < TimeSpan.Zero || hora >= TimeSpan.FromHours(24)) throw new DomainException("La hora no es válida.");
        if (numeroPersonas < 1 || numeroPersonas > PersonasMaximo)
            throw new DomainException($"El número de personas debe estar entre 1 y {PersonasMaximo}.");
        if (comentarios is { Length: > 500 }) throw new DomainException("Los comentarios no pueden superar 500 caracteres.");

        RestauranteId = restauranteId;
        MesaId = mesaId;
        ClienteId = clienteId;
        Fecha = fecha;
        Hora = hora;
        NumeroPersonas = numeroPersonas;
        Comentarios = string.IsNullOrWhiteSpace(comentarios) ? null : comentarios.Trim();
        Estado = EstadoReserva.Pendiente;
    }

    public int RestauranteId { get; private set; }
    public Restaurante? Restaurante { get; private set; }
    public int? MesaId { get; private set; }
    public Mesa? Mesa { get; private set; }
    public int ClienteId { get; private set; }
    public Usuario? Cliente { get; private set; }
    public DateOnly Fecha { get; private set; }
    public TimeSpan Hora { get; private set; }
    public int NumeroPersonas { get; private set; }
    public string? Comentarios { get; private set; }
    public string? MotivoRechazo { get; private set; }
    public EstadoReserva Estado { get; private set; }

    /// <summary>Auditoría: quién y cuándo respondió (aprobó, rechazó, marcó en mesa, completada o no-show).</summary>
    public int? RespondidoPorId { get; private set; }
    public Usuario? RespondidoPor { get; private set; }
    public DateTime? FechaRespuestaUtc { get; private set; }

    /// <summary>Cuándo se envió el recordatorio al cliente (null = aún no). Garantiza un solo recordatorio por reserva.</summary>
    public DateTime? RecordatorioEnviadoUtc { get; private set; }

    public bool OcupaMesa => EstadosActivos.Contains(Estado);

    /// <summary>Fecha y hora en que empieza la reserva (hora local del restaurante).</summary>
    public DateTime Inicio => Fecha.ToDateTime(TimeOnly.FromTimeSpan(Hora));

    /// <summary>Solo se recuerda una reserva Aprobada, una única vez.</summary>
    public bool NecesitaRecordatorio => Estado == EstadoReserva.Aprobada && RecordatorioEnviadoUtc is null;

    public void MarcarRecordatorioEnviado() => RecordatorioEnviadoUtc = DateTime.UtcNow;

    /// <summary>Dos reservas de la misma mesa se solapan si sus rangos [inicio, inicio + duración) se cruzan.</summary>
    public bool SeSolapaCon(TimeSpan horaSolicitada, TimeSpan duracion)
        => OcupaMesa && horaSolicitada < Hora + duracion && horaSolicitada + duracion > Hora;

    public void Aprobar(int adminId)
    {
        Exigir(Estado == EstadoReserva.Pendiente, "Solo una reserva pendiente puede aprobarse.");
        Responder(EstadoReserva.Aprobada, adminId);
    }

    public void Rechazar(int adminId, string? motivo)
    {
        Exigir(Estado == EstadoReserva.Pendiente, "Solo una reserva pendiente puede rechazarse.");
        if (motivo is { Length: > 500 }) throw new DomainException("El motivo no puede superar 500 caracteres.");
        MotivoRechazo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        Responder(EstadoReserva.Rechazada, adminId);
    }

    /// <summary>El cliente cancela su reserva mientras esté pendiente o aprobada.</summary>
    public void Cancelar()
    {
        Exigir(Estado is EstadoReserva.Pendiente or EstadoReserva.Aprobada, "Solo se puede cancelar una reserva pendiente o aprobada.");
        Estado = EstadoReserva.Cancelada;
    }

    public void MarcarEnMesa(int adminId)
    {
        Exigir(Estado == EstadoReserva.Aprobada, "Solo una reserva aprobada puede pasar a 'en mesa'.");
        Responder(EstadoReserva.EnMesa, adminId);
    }

    public void Completar(int adminId)
    {
        Exigir(Estado == EstadoReserva.EnMesa, "Solo una reserva 'en mesa' puede marcarse como completada.");
        Responder(EstadoReserva.Completada, adminId);
    }

    public void MarcarNoShow(int adminId)
    {
        Exigir(Estado == EstadoReserva.Aprobada, "Solo una reserva aprobada puede marcarse como no-show.");
        Responder(EstadoReserva.NoShow, adminId);
    }

    private void Responder(EstadoReserva nuevo, int adminId)
    {
        Estado = nuevo;
        RespondidoPorId = adminId;
        FechaRespuestaUtc = DateTime.UtcNow;
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new DomainException(mensaje);
    }
}
