namespace Reservas.Application;

/// <summary>Quién ejecuta una operación: su id y si es administrador del sistema (gestiona todos los restaurantes).</summary>
public sealed record Actor(int Id, bool EsAdministrador);
