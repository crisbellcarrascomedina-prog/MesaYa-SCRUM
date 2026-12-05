using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Reservas.Web.Controllers;

/// <summary>Páginas de error amigables (404 y 500).</summary>
[AllowAnonymous]
public class ErrorController : Controller
{
    [Route("Error/NotFound")]
    public IActionResult NoEncontrado()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View();
    }

    [Route("Error/ServerError")]
    public IActionResult ErrorServidor()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();
    }
}
