namespace Reservas.Application.Abstractions;

/// <summary>
/// Ejecuta una operación completa (lectura de disponibilidad + escritura) dentro de una transacción Serializable
/// y la repite si hay deadlock o duplicado, para impedir que dos clientes tomen la misma mesa a la vez.
/// Si tras los reintentos sigue el choque lanza ConflictoException.
/// </summary>
public interface IEjecutorTransaccional
{
    Task<T> EjecutarSerializableAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct = default);
}
