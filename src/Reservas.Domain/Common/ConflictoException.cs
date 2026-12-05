namespace Reservas.Domain.Common;

/// <summary>La operación choca con el estado actual (sin mesas libres, o la mesa fue ocupada al mismo tiempo por otra solicitud).</summary>
public class ConflictoException : DomainException
{
    public ConflictoException(string mensaje) : base(mensaje) { }
}
