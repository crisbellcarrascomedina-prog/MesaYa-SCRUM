using System.Reflection;
using Reservas.Application;
using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>Reloj fijo para pruebas deterministas (hora local = UTC).</summary>
public sealed class RelojFijo : TimeProvider
{
    private readonly DateTimeOffset _ahora;
    public RelojFijo(DateTime ahora) => _ahora = new DateTimeOffset(DateTime.SpecifyKind(ahora, DateTimeKind.Utc));
    public override DateTimeOffset GetUtcNow() => _ahora;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public static class Entidades
{
    /// <summary>EntidadBase.Id tiene setter protegido; las pruebas lo asignan como lo haría la base de datos.</summary>
    public static T ConId<T>(this T entidad, int id) where T : class
    {
        Establecer(entidad, "Id", id);
        return entidad;
    }

    public static void Establecer(object entidad, string propiedad, object? valor)
    {
        var tipo = entidad.GetType();
        PropertyInfo? p = null;
        while (tipo is not null && p is null) { p = tipo.GetProperty(propiedad, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly); tipo = tipo.BaseType; }
        p!.SetValue(entidad, valor);
    }
}

public sealed class UnidadTrabajoFalsa : IUnitOfWork
{
    public int Guardados { get; private set; }
    public Task<int> GuardarCambiosAsync(CancellationToken ct = default) { Guardados++; return Task.FromResult(1); }
}

public sealed class EjecutorFalso : IEjecutorTransaccional
{
    public Task<T> EjecutarSerializableAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct = default) => operacion(ct);
}

public sealed class NotificadorFalso : INotificadorReservas
{
    public List<string> Eventos { get; } = new();
    public Task NuevaReservaAsync(int reservaId, int restauranteId) { Eventos.Add($"nueva:{reservaId}"); return Task.CompletedTask; }
    public Task EstadoCambiadoAsync(int reservaId, int restauranteId, EstadoReserva estado) { Eventos.Add($"{estado}:{reservaId}"); return Task.CompletedTask; }
}

public sealed class CorreoFalso : IEmailSender
{
    public List<(string Para, string Asunto, string Cuerpo)> Enviados { get; } = new();

    /// <summary>Lo que devolverá el "servidor SMTP" en el próximo envío.</summary>
    public ResultadoEnvio Resultado { get; set; } = ResultadoEnvio.Enviado();

    /// <summary>Si se asigna, el envío lanza esta excepción (para comprobar que nunca rompe la reserva).</summary>
    public Exception? Lanzar { get; set; }

    public Task<ResultadoEnvio> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        if (Lanzar is not null) throw Lanzar;
        Enviados.Add((destinatario, asunto, cuerpoHtml));
        return Task.FromResult(Resultado);
    }
}

public sealed class NotificacionesFalsas : INotificacionRepositorio
{
    public List<NotificacionCorreo> Datos { get; } = new();

    public Task AgregarAsync(NotificacionCorreo notificacion, CancellationToken ct = default)
    {
        Datos.Add(notificacion);
        return Task.CompletedTask;
    }
}

public sealed class RestaurantesFalsos : IRestauranteRepositorio
{
    public List<Restaurante> Datos { get; } = new();

    public Task<Restaurante?> ObtenerConMesasAsync(int id, CancellationToken ct = default) => Task.FromResult(Datos.FirstOrDefault(r => r.Id == id));
    public Task<IReadOnlyList<Restaurante>> ListarDePropietarioAsync(int propietarioId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Restaurante>>(Datos.Where(r => r.PropietarioId == propietarioId).ToList());
    public Task<IReadOnlyList<int>> IdsAsync(int? propietarioId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<int>>(Datos.Where(r => propietarioId == null || r.PropietarioId == propietarioId).Select(r => r.Id).ToList());
    public Task<int> ContarMesasActivasAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => Task.FromResult(Datos.Where(r => ids.Contains(r.Id)).Sum(r => r.Mesas.Count(m => m.Activa)));
    public Task AgregarAsync(Restaurante restaurante, CancellationToken ct = default)
    {
        restaurante.ConId(Datos.Count + 1);
        Datos.Add(restaurante);
        return Task.CompletedTask;
    }
}

public sealed class ReservasFalsas : IReservaRepositorio
{
    public List<Reserva> Datos { get; } = new();
    private readonly RestaurantesFalsos _restaurantes;
    private readonly Dictionary<int, Usuario> _usuarios;

    public ReservasFalsas(RestaurantesFalsos restaurantes, params Usuario[] usuarios)
    {
        _restaurantes = restaurantes;
        _usuarios = usuarios.ToDictionary(u => u.Id);
    }

    public Task<Reserva?> ObtenerConDetalleAsync(int id, CancellationToken ct = default)
    {
        var r = Datos.FirstOrDefault(x => x.Id == id);
        if (r is not null) Completar(r);
        return Task.FromResult(r);
    }

    public Task<IReadOnlyList<Reserva>> ActivasDelDiaAsync(int restauranteId, DateOnly fecha, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Reserva>>(Datos.Where(r => r.RestauranteId == restauranteId && r.Fecha == fecha && r.OcupaMesa).ToList());

    public Task<IReadOnlyList<Reserva>> DelDiaAsync(IReadOnlyCollection<int> ids, DateOnly fecha, CancellationToken ct = default)
    {
        var lista = Datos.Where(r => ids.Contains(r.RestauranteId) && r.Fecha == fecha).ToList();
        lista.ForEach(Completar);
        return Task.FromResult<IReadOnlyList<Reserva>>(lista);
    }

    public Task<int> ContarPendientesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => Task.FromResult(Datos.Count(r => ids.Contains(r.RestauranteId) && r.Estado == EstadoReserva.Pendiente));

    public Task<IReadOnlyList<Reserva>> PendientesDeRecordatorioAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var lista = Datos.Where(r => r.Estado == EstadoReserva.Aprobada && r.RecordatorioEnviadoUtc is null && r.Fecha >= desde && r.Fecha <= hasta).ToList();
        lista.ForEach(Completar);
        return Task.FromResult<IReadOnlyList<Reserva>>(lista);
    }

    public Task<bool> HayReservasActivasEnMesaAsync(int mesaId, DateOnly desde, CancellationToken ct = default)
        => Task.FromResult(Datos.Any(r => r.MesaId == mesaId && r.Fecha >= desde && r.OcupaMesa));

    public Task AgregarAsync(Reserva reserva, CancellationToken ct = default)
    {
        reserva.ConId(Datos.Count + 1);
        Datos.Add(reserva);
        return Task.CompletedTask;
    }

    /// <summary>Simula los Include de la base de datos (restaurante, mesa y cliente cargados).</summary>
    private void Completar(Reserva r)
    {
        var restaurante = _restaurantes.Datos.First(x => x.Id == r.RestauranteId);
        Entidades.Establecer(r, nameof(Reserva.Restaurante), restaurante);
        if (r.MesaId is int mesaId) Entidades.Establecer(r, nameof(Reserva.Mesa), restaurante.Mesas.FirstOrDefault(m => m.Id == mesaId));
        if (_usuarios.TryGetValue(r.ClienteId, out var cliente)) Entidades.Establecer(r, nameof(Reserva.Cliente), cliente);
        if (_usuarios.TryGetValue(restaurante.PropietarioId, out var propietario)) Entidades.Establecer(restaurante, nameof(Restaurante.Propietario), propietario);
    }
}

public sealed class UsuariosFalsos : IUsuarioRepositorio
{
    public List<Usuario> Datos { get; } = new();

    public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default) => Task.FromResult(Datos.FirstOrDefault(u => u.Email == email));
    public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Datos.FirstOrDefault(u => u.Id == id));
    public Task<IReadOnlyList<Usuario>> ListarUsuariosAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Usuario>>(Datos);
    public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
    {
        usuario.ConId(Datos.Count + 1);
        Datos.Add(usuario);
        return Task.CompletedTask;
    }
}

public sealed class HasherFalso : IPasswordHasher
{
    public string Hash(string password) => "hash:" + password;
    public bool Verificar(string hash, string password) => hash == "hash:" + password;
}
