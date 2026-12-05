namespace Reservas.Domain.Entities;

/// <summary>Roles del sistema. Administrador: todo el sistema; Propietario: sus restaurantes; Cliente: sus reservas.</summary>
public enum Rol
{
    Administrador = 1,
    Propietario = 2,
    Cliente = 3
}
