using Reservas.Domain.Entities;

namespace Reservas.Application.Abstractions;

/// <summary>Avisa en tiempo real al panel de los administradores (la capa Web lo implementa con SignalR).</summary>
public interface INotificadorReservas
{
    Task NuevaReservaAsync(int reservaId, int restauranteId);
    Task EstadoCambiadoAsync(int reservaId, int restauranteId, EstadoReserva estado);
}

/// <summary>Valor por defecto cuando no hay canal en tiempo real (API, pruebas).</summary>
public sealed class NotificadorNulo : INotificadorReservas
{
    public Task NuevaReservaAsync(int reservaId, int restauranteId) => Task.CompletedTask;
    public Task EstadoCambiadoAsync(int reservaId, int restauranteId, EstadoReserva estado) => Task.CompletedTask;
}
