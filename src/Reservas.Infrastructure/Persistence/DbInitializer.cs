using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reservas.Application.Abstractions;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Persistence;

/// <summary>
/// Crea/actualiza la base de datos en SQL Server y carga los datos iniciales: permisos, administrador y, en
/// desarrollo, un propietario, un cliente y seis restaurantes de ejemplo.
/// </summary>
public static class DbInitializer
{
    private sealed record CuentaInicial(string Email, string Nombre, Rol Rol, string Clave);

    private sealed record PerfilInicial(string Nombre, string Direccion, TimeSpan Apertura, TimeSpan Cierre, int Duracion,
        string Descripcion, string Telefono, string Menu, (string Numero, int Capacidad)[] Mesas);

    public static async Task InicializarAsync(IServiceProvider services, IConfiguration config, bool esDesarrollo)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        // Si el proyecto ya tiene migraciones (dotnet ef migrations add) se aplican; si no, se crea el esquema directamente.
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else
        {
            await db.Database.EnsureCreatedAsync();
            // EnsureCreated no modifica una base ya existente: este paso agrega lo nuevo (tabla de notificaciones, etc.).
            await ActualizacionEsquema.AplicarAsync(db);
        }

        var cuentas = new[]
        {
            new CuentaInicial("admin@reservas.com", "Administrador Demo", Rol.Administrador, config["Seed:AdminPassword"] ?? "Admin123!"),
            new CuentaInicial("propietario@reservas.com", "Propietario Demo", Rol.Propietario, config["Seed:PropietarioPassword"] ?? "Propietario123!"),
            new CuentaInicial("cliente@reservas.com", "Cliente Demo", Rol.Cliente, config["Seed:ClientePassword"] ?? "Cliente123!")
        };

        // Rescate (solo Desarrollo): con "Seed:RestablecerPasswords": true las cuentas de ejemplo vuelven a su contraseña
        // inicial, activas, desbloqueadas y con su rol. Útil si se olvidó la clave o la cuenta quedó bloqueada.
        var restablecer = esDesarrollo && bool.TryParse(config["Seed:RestablecerPasswords"], out var r) && r;

        // El administrador se crea siempre (si no hay usuarios); las cuentas de ejemplo, solo en desarrollo.
        var aCrear = esDesarrollo ? cuentas : cuentas.Where(c => c.Rol == Rol.Administrador && !db.Usuarios.Any()).ToArray();
        foreach (var cuenta in aCrear)
        {
            var existente = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == cuenta.Email);
            if (existente is null)
            {
                db.Usuarios.Add(new Usuario(cuenta.Email, cuenta.Nombre, hasher.Hash(cuenta.Clave), cuenta.Rol));
            }
            else if (restablecer)
            {
                existente.CambiarPasswordHash(hasher.Hash(cuenta.Clave));
                existente.Actualizar(existente.NombreCompleto, cuenta.Rol);
                existente.Activar();
                existente.Desbloquear();
            }
        }
        await db.SaveChangesAsync();

        if (esDesarrollo)
        {
            var propietario = await db.Usuarios.FirstAsync(u => u.Email == "propietario@reservas.com");
            var nombresExistentes = await db.Restaurantes.Select(r => r.Nombre).ToListAsync();

            // Cada perfil: nombre, dirección, apertura, cierre, duración (min), descripción, teléfono, menú (un plato por línea), mesas (número, capacidad).
            var perfiles = new[]
            {
                new PerfilInicial("El Fogón Criollo", "Av. Enriquillo, Santo Domingo", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), 90,
                    "Cocina dominicana tradicional en un ambiente familiar.", "809-555-0100",
                    "Sancocho\nMofongo con chicharrón\nPescado con coco\nTres golpes\nChicharrón de pollo",
                    new[] { ("1", 2), ("2", 2), ("3", 4), ("4", 4), ("5", 6), ("6", 8) }),

                new PerfilInicial("La Trattoria Bella Vista", "Calle Gustavo Mejía Ricart 54, Piantini, Santo Domingo", new TimeSpan(12, 0, 0), new TimeSpan(23, 0, 0), 105,
                    "Pastas frescas, pizzas al horno de leña y vinos selectos en un salón acogedor con velas.", "809-555-0111",
                    "Carpaccio de res\nLasaña de la casa\nRavioli de espinaca y ricota\nPizza margarita al horno de leña\nRisotto de hongos\nTiramisú",
                    new[] { ("A1", 2), ("A2", 2), ("B1", 4), ("B2", 4), ("B3", 4), ("C1", 6), ("C2", 10) }),

                new PerfilInicial("Mar y Sol Marisquería", "Malecón Center, Av. George Washington, Santo Domingo", new TimeSpan(11, 30, 0), new TimeSpan(23, 0, 0), 90,
                    "Pescados y mariscos frescos del día con vista al mar Caribe.", "809-555-0122",
                    "Ceviche de pescado\nLangosta a la parrilla\nCamarones al ajillo\nPulpo a la gallega\nPescado frito con tostones\nArroz con mariscos",
                    new[] { ("T1", 2), ("T2", 2), ("T3", 4), ("T4", 4), ("T5", 6), ("T6", 6), ("T7", 8) }),

                new PerfilInicial("Sakura Sushi Bar", "Av. Winston Churchill 1099, Evaristo Morales, Santo Domingo", new TimeSpan(12, 0, 0), new TimeSpan(22, 30, 0), 75,
                    "Sushi, sashimi y platos calientes japoneses preparados al momento frente a la barra.", "809-555-0133",
                    "Sashimi de atún\nRoll Dragón\nNigiri variado\nTempura de camarones\nRamen de cerdo\nMochi de té verde",
                    new[] { ("Barra 1", 2), ("Barra 2", 2), ("Barra 3", 2), ("M1", 4), ("M2", 4), ("M3", 6) }),

                new PerfilInicial("Parrilla Don Aurelio", "Av. 27 de Febrero 215, Santo Domingo", new TimeSpan(12, 0, 0), new TimeSpan(23, 59, 0), 120,
                    "Carnes a la brasa, cortes premium y guarniciones criollas para compartir en familia.", "809-555-0144",
                    "Churrasco argentino\nCostillas BBQ\nPicaña a la parrilla\nChorizo y morcilla\nYuca frita\nEnsalada de aguacate",
                    new[] { ("1", 4), ("2", 4), ("3", 4), ("4", 6), ("5", 8), ("6", 12) }),

                new PerfilInicial("Café del Parque", "Parque Mirador Sur, Santo Domingo", new TimeSpan(7, 0, 0), new TimeSpan(21, 0, 0), 60,
                    "Desayunos, repostería artesanal y café de altura en una terraza rodeada de árboles.", "809-555-0155",
                    "Tostadas de aguacate\nPancakes con frutas\nSándwich de pollo y pesto\nCroissant relleno\nCheesecake de guayaba\nCafé de especialidad",
                    new[] { ("P1", 2), ("P2", 2), ("P3", 2), ("P4", 4), ("P5", 4), ("P6", 6) }),
            };

            foreach (var perfil in perfiles.Where(p => !nombresExistentes.Contains(p.Nombre)))
            {
                var restaurante = new Restaurante(propietario.Id, perfil.Nombre, perfil.Direccion, perfil.Apertura, perfil.Cierre,
                    perfil.Duracion, perfil.Descripcion, perfil.Telefono, perfil.Menu);

                foreach (var (numero, capacidad) in perfil.Mesas)
                    restaurante.AgregarMesa(numero, capacidad);

                db.Restaurantes.Add(restaurante);
            }
            await db.SaveChangesAsync();
        }

        await SembrarPermisosAsync(db);
    }

    /// <summary>
    /// Crea los permisos del catálogo que aún no existen y, solo para esos permisos nuevos, aplica la asignación
    /// por defecto de cada rol. Así un permiso que el administrador quitó a propósito no se vuelve a agregar al reiniciar.
    /// </summary>
    private static async Task SembrarPermisosAsync(AppDbContext db)
    {
        var existentes = await db.Permisos.Select(p => p.Nombre).ToListAsync();
        var nuevos = Permisos.Catalogo
            .Where(c => !existentes.Contains(c.Nombre, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (nuevos.Count == 0) return;

        db.Permisos.AddRange(nuevos.Select(c => new Permiso(c.Nombre, c.Modulo, c.Descripcion)));
        await db.SaveChangesAsync();

        var ids = await db.Permisos.ToDictionaryAsync(p => p.Nombre, p => p.Id, StringComparer.OrdinalIgnoreCase);
        var nombresNuevos = nuevos.Select(n => n.Nombre).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var rol in Enum.GetValues<Rol>())
        {
            foreach (var nombre in Permisos.PorDefecto(rol).Where(n => nombresNuevos.Contains(n)))
                db.RolPermisos.Add(new RolPermiso(rol, ids[nombre]));
        }

        await db.SaveChangesAsync();
    }
}
