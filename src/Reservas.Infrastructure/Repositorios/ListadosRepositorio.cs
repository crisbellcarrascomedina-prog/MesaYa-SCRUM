using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Application.Listados;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

/// <summary>Lecturas paginadas con búsqueda: filtran y paginan en SQL Server, sin seguimiento de cambios.</summary>
public class ListadosRepositorio : IListadosRepositorio
{
    private static readonly Expression<Func<Reserva, ReservaDto>> AReservaDto = r => new ReservaDto(
        r.Id, r.RestauranteId, r.Restaurante!.Nombre, r.Mesa != null ? r.Mesa.Numero : null, r.Fecha, r.Hora,
        r.NumeroPersonas, r.Comentarios, r.MotivoRechazo, r.Estado, r.Cliente!.NombreCompleto, r.Cliente.Email,
        r.RespondidoPor != null ? r.RespondidoPor.NombreCompleto : null, r.FechaRespuestaUtc);

    private readonly AppDbContext _db;
    public ListadosRepositorio(AppDbContext db) => _db = db;

    public async Task<Pagina<RestauranteResumenDto>> BuscarRestaurantesAsync(string? texto, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = _db.Restaurantes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(r => r.Nombre.Contains(t) || r.Direccion.Contains(t)
                || (r.Descripcion != null && r.Descripcion.Contains(t)));
        }

        var total = await consulta.CountAsync(ct);
        var actual = Pagina<RestauranteResumenDto>.PaginaValida(pagina, tamano, total);
        var filas = await consulta
            .OrderBy(r => r.Nombre)
            .Skip((actual - 1) * tamano).Take(tamano)
            .Select(r => new RestauranteResumenDto(r.Id, r.Nombre, r.Descripcion, r.Direccion, r.Telefono,
                r.HoraApertura, r.HoraCierre, r.DuracionReservaMinutos, r.Mesas.Count(m => m.Activa)))
            .ToListAsync(ct);

        return new Pagina<RestauranteResumenDto>(filas, actual, tamano, total);
    }

    public async Task<Pagina<ReservaDto>> BuscarReservasGestionAsync(IReadOnlyCollection<int> restauranteIds, EstadoReserva? estado,
        DateOnly? fecha, string? texto, int pagina, int tamano, CancellationToken ct = default)
    {
        var ids = restauranteIds.ToList();
        var consulta = _db.Reservas.AsNoTracking().Where(r => ids.Contains(r.RestauranteId));

        if (estado is not null) consulta = consulta.Where(r => r.Estado == estado);
        if (fecha is not null) consulta = consulta.Where(r => r.Fecha == fecha);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(r => r.Cliente!.NombreCompleto.Contains(t) || r.Cliente.Email.Contains(t)
                || r.Restaurante!.Nombre.Contains(t));
        }

        return await PaginarAsync(consulta.OrderByDescending(r => r.CreadoUtc).ThenByDescending(r => r.Id), pagina, tamano, ct);
    }

    public async Task<Pagina<ReservaDto>> BuscarReservasDeClienteAsync(int clienteId, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = _db.Reservas.AsNoTracking().Where(r => r.ClienteId == clienteId)
            .OrderByDescending(r => r.Fecha).ThenByDescending(r => r.Hora).ThenByDescending(r => r.Id);
        return await PaginarAsync(consulta, pagina, tamano, ct);
    }

    public async Task<Pagina<AuditLogDto>> BuscarAuditoriaAsync(DateTime desdeUtc, DateTime hastaUtc, string? texto, int pagina, int tamano,
        CancellationToken ct = default)
    {
        var consulta = _db.AuditLogs.AsNoTracking().Where(a => a.FechaUtc >= desdeUtc && a.FechaUtc < hastaUtc);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(a => a.UsuarioNombre.Contains(t)
                || a.Accion.Contains(t)
                || a.Entidad.Contains(t)
                || (a.Campo != null && a.Campo.Contains(t))
                || a.EntidadId == t);
        }

        var total = await consulta.CountAsync(ct);
        var actual = Pagina<AuditLogDto>.PaginaValida(pagina, tamano, total);
        var filas = await consulta
            .OrderByDescending(a => a.FechaUtc).ThenByDescending(a => a.Id)
            .Skip((actual - 1) * tamano).Take(tamano)
            .Select(a => new AuditLogDto(a.Id, a.FechaUtc, a.UsuarioNombre, a.Accion, a.Entidad, a.EntidadId, a.Campo,
                a.ValorAnterior, a.ValorNuevo))
            .ToListAsync(ct);

        return new Pagina<AuditLogDto>(filas, actual, tamano, total);
    }

    public async Task<Pagina<NotificacionDto>> BuscarNotificacionesAsync(IReadOnlyCollection<int>? restauranteIds, EstadoEnvio? estado,
        string? texto, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = _db.Notificaciones.AsNoTracking();

        if (restauranteIds is not null)
        {
            var ids = restauranteIds.ToList();
            consulta = consulta.Where(n => n.Reserva != null && ids.Contains(n.Reserva.RestauranteId));
        }
        if (estado is not null) consulta = consulta.Where(n => n.Estado == estado);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(n => n.Destinatario.Contains(t) || n.Asunto.Contains(t));
        }

        var total = await consulta.CountAsync(ct);
        var actual = Pagina<NotificacionDto>.PaginaValida(pagina, tamano, total);
        var filas = await consulta
            .OrderByDescending(n => n.CreadoUtc).ThenByDescending(n => n.Id)
            .Skip((actual - 1) * tamano).Take(tamano)
            .Select(n => new NotificacionDto(n.Id, n.CreadoUtc, n.Tipo, n.Destinatario, n.Asunto, n.Estado, n.Error, n.ReservaId))
            .ToListAsync(ct);

        return new Pagina<NotificacionDto>(filas, actual, tamano, total);
    }

    private static async Task<Pagina<ReservaDto>> PaginarAsync(IOrderedQueryable<Reserva> consulta, int pagina, int tamano, CancellationToken ct)
    {
        var total = await consulta.CountAsync(ct);
        var actual = Pagina<ReservaDto>.PaginaValida(pagina, tamano, total);
        var filas = await consulta.Skip((actual - 1) * tamano).Take(tamano).Select(AReservaDto).ToListAsync(ct);
        return new Pagina<ReservaDto>(filas, actual, tamano, total);
    }
}
