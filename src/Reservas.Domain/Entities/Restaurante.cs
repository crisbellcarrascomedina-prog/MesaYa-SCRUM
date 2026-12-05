using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Restaurante con su perfil, horario y mesas. Pertenece a un propietario (o administrador).</summary>
public class Restaurante : EntidadBase
{
    public const int DuracionMinima = 30;
    public const int DuracionMaxima = 240;

    private readonly List<Mesa> _mesas = new();

    private Restaurante()
    {
        Nombre = string.Empty;
        Direccion = string.Empty;
    }

    public Restaurante(int propietarioId, string nombre, string direccion, TimeSpan apertura, TimeSpan cierre,
        int duracionReservaMinutos = 90, string? descripcion = null, string? telefono = null, string? menu = null)
    {
        if (propietarioId <= 0) throw new DomainException("El propietario no es válido.");
        Nombre = string.Empty;
        Direccion = string.Empty;
        PropietarioId = propietarioId;
        Actualizar(nombre, direccion, apertura, cierre, duracionReservaMinutos, descripcion, telefono, menu);
    }

    public int PropietarioId { get; private set; }
    public Usuario? Propietario { get; private set; }
    public string Nombre { get; private set; }
    public string? Descripcion { get; private set; }
    public string Direccion { get; private set; }
    public string? Telefono { get; private set; }

    /// <summary>Menú: un plato por línea.</summary>
    public string? Menu { get; private set; }

    public TimeSpan HoraApertura { get; private set; }
    public TimeSpan HoraCierre { get; private set; }
    public int DuracionReservaMinutos { get; private set; }

    public IReadOnlyCollection<Mesa> Mesas => _mesas;

    public TimeSpan DuracionReserva => TimeSpan.FromMinutes(DuracionReservaMinutos);

    public void Actualizar(string nombre, string direccion, TimeSpan apertura, TimeSpan cierre, int duracionReservaMinutos,
        string? descripcion, string? telefono, string? menu)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new DomainException("El nombre del restaurante es obligatorio.");
        if (string.IsNullOrWhiteSpace(direccion)) throw new DomainException("La dirección es obligatoria.");
        if (apertura < TimeSpan.Zero || apertura >= TimeSpan.FromHours(24) || cierre <= TimeSpan.Zero || cierre > TimeSpan.FromHours(24))
            throw new DomainException("El horario no es válido.");
        if (cierre <= apertura) throw new DomainException("La hora de cierre debe ser posterior a la de apertura.");
        if (duracionReservaMinutos < DuracionMinima || duracionReservaMinutos > DuracionMaxima)
            throw new DomainException($"La duración de la reserva debe estar entre {DuracionMinima} y {DuracionMaxima} minutos.");

        Nombre = nombre.Trim();
        Direccion = direccion.Trim();
        HoraApertura = apertura;
        HoraCierre = cierre;
        DuracionReservaMinutos = duracionReservaMinutos;
        Descripcion = Limpiar(descripcion);
        Telefono = Limpiar(telefono);
        Menu = Limpiar(menu);
    }

    public Mesa AgregarMesa(string numero, int capacidad)
    {
        var mesa = new Mesa(numero, capacidad);
        if (_mesas.Any(m => string.Equals(m.Numero, mesa.Numero, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Ya existe la mesa '{mesa.Numero}' en este restaurante.");
        _mesas.Add(mesa);
        return mesa;
    }

    public bool PerteneceA(int usuarioId) => PropietarioId == usuarioId;

    public Mesa ObtenerMesa(int mesaId)
        => _mesas.FirstOrDefault(m => m.Id == mesaId) ?? throw new KeyNotFoundException($"Mesa {mesaId} no encontrada.");

    public void QuitarMesa(int mesaId) => _mesas.Remove(ObtenerMesa(mesaId));

    /// <summary>El horario de atención admite que la reserva comience entre la apertura y el cierre.</summary>
    public bool EstaDentroDelHorario(TimeSpan hora) => hora >= HoraApertura && hora <= HoraCierre;

    /// <summary>
    /// Elige la mesa activa más pequeña que alcance para el grupo y no tenga otra reserva activa que se solape
    /// con [hora, hora + duración). <paramref name="reservasActivasDelDia"/> son las del mismo día (Pendiente/Aprobada/EnMesa).
    /// </summary>
    public Mesa? BuscarMesaDisponible(TimeSpan hora, int numeroPersonas, IEnumerable<Reserva> reservasActivasDelDia)
    {
        var reservas = reservasActivasDelDia.ToList();
        return _mesas
            .Where(m => m.Activa && m.Capacidad >= numeroPersonas)
            .OrderBy(m => m.Capacidad).ThenBy(m => m.Numero)
            .FirstOrDefault(m => !reservas.Any(r => r.MesaId == m.Id && r.SeSolapaCon(hora, DuracionReserva)));
    }

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
