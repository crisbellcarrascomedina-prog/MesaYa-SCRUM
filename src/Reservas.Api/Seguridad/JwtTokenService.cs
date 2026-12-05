using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Reservas.Application.Seguridad;

namespace Reservas.Api.Seguridad;

public interface ITokenService
{
    /// <summary>Genera un token JWT firmado con el id, nombre, usuario y rol de la persona.</summary>
    (string Token, DateTime ExpiraUtc) Crear(UsuarioDto usuario);
}

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _opciones;

    public JwtTokenService(JwtOptions opciones) => _opciones = opciones;

    public (string Token, DateTime ExpiraUtc) Crear(UsuarioDto usuario)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opciones.ExpiraMinutos);
        var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreCompleto),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Rol)
            }),
            Issuer = _opciones.Issuer,
            Audience = _opciones.Audience,
            Expires = expira,
            SigningCredentials = new SigningCredentials(llave, SecurityAlgorithms.HmacSha256)
        };

        var manejador = new JwtSecurityTokenHandler();
        return (manejador.WriteToken(manejador.CreateToken(descriptor)), expira);
    }
}
