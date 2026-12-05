using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Seguridad;
using Reservas.Domain.Entities;
using Reservas.Web.Models;
using Reservas.Web.Seguridad;

namespace Reservas.Web.Controllers;

/// <summary>HU-22 · Registro de correos: qué se envió, a quién, cuándo y si salió bien.</summary>
[Authorize(Policy = Permisos.NotificacionesVer)]
public class NotificacionesController : Controller
{
    private readonly ListadosService _listados;

    public NotificacionesController(ListadosService listados) => _listados = listados;

    public async Task<IActionResult> Index(string? estado, string? texto, int? pagina)
    {
        EstadoEnvio? filtro = Enum.TryParse<EstadoEnvio>(estado, ignoreCase: true, out var e) ? e : null;
        return View(new NotificacionesViewModel
        {
            Pagina = await _listados.NotificacionesAsync(User.ComoActor(), filtro, texto, pagina),
            Estado = filtro?.ToString(),
            Texto = texto
        });
    }
}
