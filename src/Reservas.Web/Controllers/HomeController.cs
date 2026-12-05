using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Restaurantes;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

public class HomeController : Controller
{
    private readonly ListadosService _listados;

    public HomeController(ListadosService listados) => _listados = listados;

    /// <summary>Catálogo público de restaurantes con búsqueda por nombre o dirección.</summary>
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? texto, int? pagina)
        => View(new ListadoViewModel<RestauranteResumenDto>
        {
            Pagina = await _listados.RestaurantesAsync(texto, pagina),
            Texto = texto
        });

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
