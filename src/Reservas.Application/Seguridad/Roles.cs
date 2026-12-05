namespace Reservas.Application.Seguridad;

/// <summary>Nombres de rol usados en las reclamaciones (claims) y en [Authorize].</summary>
public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Propietario = "Propietario";
    public const string Cliente = "Cliente";
}
