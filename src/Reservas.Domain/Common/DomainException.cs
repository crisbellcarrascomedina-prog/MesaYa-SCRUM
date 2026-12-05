namespace Reservas.Domain.Common;

/// <summary>Violación de una regla de negocio del dominio.</summary>
public class DomainException : Exception
{
    public DomainException(string mensaje) : base(mensaje) { }
}
