using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reservas.Application.Abstractions;
using Reservas.Infrastructure.Correo;
using Reservas.Infrastructure.Persistence;
using Reservas.Infrastructure.Repositorios;
using Reservas.Infrastructure.Seguridad;

namespace Reservas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

        // La auditoría necesita saber quién opera; la capa Web/Api reemplaza este valor por el usuario de la sesión.
        services.TryAddSingleton<IUsuarioActual, UsuarioSistema>();
        services.AddSingleton<AuditoriaInterceptor>();

        // Pool de DbContext + reintentos ante fallos transitorios de SQL Server + auditoría automática.
        services.AddDbContextPool<AppDbContext>((sp, o) =>
        {
            o.UseSqlServer(cs, sql => sql.EnableRetryOnFailure());
            o.AddInterceptors(sp.GetRequiredService<AuditoriaInterceptor>());
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IEjecutorTransaccional, EjecutorTransaccional>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IRestauranteRepositorio, RestauranteRepositorio>();
        services.AddScoped<IReservaRepositorio, ReservaRepositorio>();
        services.AddScoped<IListadosRepositorio, ListadosRepositorio>();
        services.AddScoped<INotificacionRepositorio, NotificacionRepositorio>();
        services.AddScoped<IPermisoRepositorio, PermisoRepositorio>();
        services.AddScoped<IAuditoriaRepositorio, AuditoriaRepositorio>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.AddSingleton(new CorreoOpciones(
            config["Correo:Host"] ?? string.Empty,
            int.TryParse(config["Correo:Puerto"], out var puerto) ? puerto : 587,
            config["Correo:Remitente"] ?? string.Empty,
            config["Correo:Clave"] ?? string.Empty,
            config["Correo:NombreRemitente"] ?? "MesaYa"));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
