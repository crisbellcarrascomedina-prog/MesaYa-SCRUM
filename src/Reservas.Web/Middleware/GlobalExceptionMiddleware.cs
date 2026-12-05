using System.Security.Claims;

namespace Reservas.Web.Middleware;

/// <summary>
/// Registra las excepciones no controladas (con ruta y usuario) y lleva a una página de error amigable;
/// las rutas inexistentes (404) también terminan en una página propia.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate siguiente, ILogger<GlobalExceptionMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Las propias páginas de error devuelven su código HTTP sin redirigir (evita bucles).
        if (context.Request.Path.StartsWithSegments("/Error"))
        {
            await _siguiente(context);
            return;
        }

        try
        {
            await _siguiente(context);

            if (context.Response.StatusCode == StatusCodes.Status404NotFound
                && !context.Response.HasStarted
                && !Path.HasExtension(context.Request.Path.Value)
                && !EsAjax(context.Request))
            {
                context.Response.Redirect("/Error/NotFound");
            }
        }
        catch (Exception ex)
        {
            var usuario = context.User.FindFirst(ClaimTypes.Name)?.Value ?? "anónimo";
            _logger.LogError(ex, "Error no controlado en {Metodo} {Ruta} (usuario: {Usuario})",
                context.Request.Method, context.Request.Path, usuario);

            if (context.Response.HasStarted) throw;

            if (EsAjax(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                return;
            }

            context.Response.Redirect("/Error/ServerError");
        }
    }

    private static bool EsAjax(HttpRequest request)
        => string.Equals(request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
           || request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
