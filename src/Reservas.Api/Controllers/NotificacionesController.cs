using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Api.Seguridad;
using Reservas.Application.Listados;
using Reservas.Application.Notificaciones;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;

namespace Reservas.Api.Controllers;

/// <summary>HU-22 · Registro de los correos enviados. (Los recordatorios los envía la aplicación Web.)</summary>
[ApiController]
[Route("api/notificaciones")]
public class NotificacionesController : ControllerBase
{
    private readonly ListadosService _listados;

    public NotificacionesController(ListadosService listados) => _listados = listados;

    /// <summary>
    /// Correos enviados, del más reciente al más antiguo. El administrador ve todos; el propietario, los de reservas de sus
    /// restaurantes. Filtros: <c>estado</c> (Enviado, Fallido, NoConfigurado) y <c>texto</c> (destinatario o asunto).
    /// </summary>
    [HttpGet]
    [Authorize(Policy = Permisos.NotificacionesVer)]
    public async Task<ActionResult<Pagina<NotificacionDto>>> Listar(EstadoEnvio? estado, string? texto, int? pagina, int? tamano,
        CancellationToken ct)
        => Ok(await _listados.NotificacionesAsync(User.ComoActor(), estado, texto, pagina, tamano, ct));
}
