namespace Reservas.Application.Abstractions;

/// <summary>Usuario que ejecuta la operación (lo usa la auditoría). Sin sesión: Id nulo y nombre "Sistema".</summary>
public interface IUsuarioActual
{
    int? Id { get; }
    string Nombre { get; }
}
