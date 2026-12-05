namespace Reservas.Domain.Entities;

public enum EstadoReserva
{
    Pendiente = 0,
    Aprobada = 1,
    Rechazada = 2,
    Cancelada = 3,
    /// <summary>El cliente llegó y está sentado (servicio en curso).</summary>
    EnMesa = 4,
    /// <summary>El servicio terminó con normalidad.</summary>
    Completada = 5,
    /// <summary>El cliente no se presentó.</summary>
    NoShow = 6
}
