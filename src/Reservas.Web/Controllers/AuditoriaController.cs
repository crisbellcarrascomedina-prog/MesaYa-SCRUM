using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Seguridad;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

/// <summary>Bitácora de auditoría: quién cambió qué y cuándo.</summary>
[Authorize(Policy = Permisos.AuditoriaVer)]
public class AuditoriaController : Controller
{
    private readonly ListadosService _listados;
    public AuditoriaController(ListadosService listados) => _listados = listados;

    /// <summary>Por defecto muestra los últimos 7 días.</summary>
    public async Task<IActionResult> Index(string? desde, string? hasta, string? texto, int? pagina)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Now);
        var fin = DateOnly.TryParse(hasta, out var h) ? h : hoy;
        var inicio = DateOnly.TryParse(desde, out var d) ? d : fin.AddDays(-6);
        if (fin < inicio) (inicio, fin) = (fin, inicio);

        return View(new AuditoriaListadoViewModel
        {
            Pagina = await _listados.AuditoriaAsync(inicio, fin, texto, pagina),
            Texto = texto,
            Desde = inicio,
            Hasta = fin
        });
    }
}
