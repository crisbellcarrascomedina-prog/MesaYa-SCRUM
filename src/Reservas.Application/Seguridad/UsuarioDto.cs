using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

public sealed record UsuarioDto(int Id, string Email, string NombreCompleto, string Rol)
{
    public static UsuarioDto Desde(Usuario u) => new(u.Id, u.Email, u.NombreCompleto, u.Rol.ToString());
}
