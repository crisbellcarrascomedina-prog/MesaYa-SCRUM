using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Reservas.Application.Abstractions;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Web.Realtime;

/// <summary>
/// Canal en tiempo real del panel. Solo se conecta quien tiene el permiso Panel.Ver (cookie de sesión). Los eventos
/// solo llevan ids y el estado (sin datos personales): el panel vuelve a pedir su contenido al servidor, que filtra
/// por los restaurantes de cada usuario.
/// </summary>
[Authorize(Policy = Permisos.PanelVer)]
public class ReservasHub : Hub
{
    public const string Grupo = "gestion";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, Grupo);
        await base.OnConnectedAsync();
    }
}

/// <summary>Implementación de <see cref="INotificadorReservas"/> con SignalR.</summary>
public sealed class HubNotificador : INotificadorReservas
{
    private readonly IHubContext<ReservasHub> _hub;

    public HubNotificador(IHubContext<ReservasHub> hub) => _hub = hub;

    public Task NuevaReservaAsync(int reservaId, int restauranteId)
        => _hub.Clients.Group(ReservasHub.Grupo).SendAsync("NuevaReserva", new { reservaId, restauranteId });

    public Task EstadoCambiadoAsync(int reservaId, int restauranteId, EstadoReserva estado)
        => _hub.Clients.Group(ReservasHub.Grupo).SendAsync("EstadoCambiado", new { reservaId, restauranteId, estado = estado.ToString() });
}
