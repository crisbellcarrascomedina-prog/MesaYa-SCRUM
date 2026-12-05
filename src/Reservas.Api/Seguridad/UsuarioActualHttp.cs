using System.Security.Claims;
using Reservas.Application.Abstractions;

namespace Reservas.Api.Seguridad;

/// <summary>Usuario del token de la petición actual; lo usa la auditoría para saber quién hizo cada cambio.</summary>
public sealed class UsuarioActualHttp : IUsuarioActual
{
    private readonly IHttpContextAccessor _http;

    public UsuarioActualHttp(IHttpContextAccessor http) => _http = http;

    public int? Id
    {
        get
        {
            var texto = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(texto, out var id) ? id : null;
        }
    }

    public string Nombre => _http.HttpContext?.User.Identity?.Name ?? "Sistema";
}
