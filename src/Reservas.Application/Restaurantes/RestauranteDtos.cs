using Reservas.Domain.Entities;

namespace Reservas.Application.Restaurantes;

public sealed record MesaDto(int Id, string Numero, int Capacidad, bool Activa)
{
    public static MesaDto Desde(Mesa m) => new(m.Id, m.Numero, m.Capacidad, m.Activa);
}

/// <summary>Fila del catálogo de restaurantes.</summary>
public sealed record RestauranteResumenDto(int Id, string Nombre, string? Descripcion, string Direccion, string? Telefono,
    TimeSpan HoraApertura, TimeSpan HoraCierre, int DuracionReservaMinutos, int MesasActivas)
{
    public string Horario => $"{HoraApertura:hh\\:mm} – {HoraCierre:hh\\:mm}";
}

public sealed record RestauranteDto(int Id, int PropietarioId, string Nombre, string? Descripcion, string Direccion, string? Telefono,
    string? Menu, TimeSpan HoraApertura, TimeSpan HoraCierre, int DuracionReservaMinutos, IReadOnlyList<MesaDto> Mesas)
{
    public int MesasActivas => Mesas.Count(m => m.Activa);
    public string Horario => $"{HoraApertura:hh\\:mm} – {HoraCierre:hh\\:mm}";

    public IReadOnlyList<string> Platos => string.IsNullOrWhiteSpace(Menu)
        ? Array.Empty<string>()
        : Menu.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static RestauranteDto Desde(Restaurante r) => new(r.Id, r.PropietarioId, r.Nombre, r.Descripcion, r.Direccion, r.Telefono,
        r.Menu, r.HoraApertura, r.HoraCierre, r.DuracionReservaMinutos,
        r.Mesas.OrderBy(m => m.Numero).Select(MesaDto.Desde).ToList());
}

/// <summary>Datos del formulario de restaurante (alta y edición).</summary>
public sealed record RestauranteDatos(string Nombre, string Direccion, TimeSpan HoraApertura, TimeSpan HoraCierre,
    int DuracionReservaMinutos, string? Descripcion, string? Telefono, string? Menu);
