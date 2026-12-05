using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reservas.Application.Abstractions;
using Reservas.Application.Listados;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Application.Seguridad;

namespace Reservas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<INotificadorReservas, NotificadorNulo>();

        services.AddScoped<AuthService>();
        services.AddScoped<RestauranteService>();
        services.AddScoped<ReservaService>();
        services.AddScoped<GestionReservasService>();
        services.AddScoped<NotificacionesService>();
        services.AddScoped<ListadosService>();
        services.AddScoped<PermisoService>();
        services.AddScoped<UsuarioAdminService>();
        services.AddScoped<AuditoriaService>();
        return services;
    }
}
