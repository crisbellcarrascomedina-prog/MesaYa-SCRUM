namespace Reservas.Domain.Common;

public abstract class EntidadBase
{
    public int Id { get; protected set; }
    public DateTime CreadoUtc { get; protected set; } = DateTime.UtcNow;
}
