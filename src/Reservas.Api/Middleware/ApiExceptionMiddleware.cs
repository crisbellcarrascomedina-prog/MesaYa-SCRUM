using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Reservas.Domain.Common;

namespace Reservas.Api.Middleware;

/// <summary>
/// Convierte las excepciones en respuestas ProblemDetails: regla de negocio → 400, conflicto (sin mesas, mesa ocupada) → 409, no encontrado → 404,
/// cualquier otra → 500 (se registra con ruta y usuario, sin exponer el detalle al cliente).
/// </summary>
public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate siguiente, ILogger<ApiExceptionMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _siguiente(context);
        }
        catch (ConflictoException ex)
        {
            await Responder(context, StatusCodes.Status409Conflict, "Conflicto", ex.Message);
        }
        catch (DomainException ex)
        {
            await Responder(context, StatusCodes.Status400BadRequest, "Regla de negocio incumplida", ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            await Responder(context, StatusCodes.Status404NotFound, "Recurso no encontrado", ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var usuario = context.User.Identity?.Name ?? "anónimo";
            _logger.LogError(ex, "Error no controlado en {Metodo} {Ruta} (usuario: {Usuario})",
                context.Request.Method, context.Request.Path, usuario);
            await Responder(context, StatusCodes.Status500InternalServerError, "Error interno",
                "Ocurrió un error inesperado. Intente de nuevo o contacte al administrador.");
        }
    }

    private static async Task Responder(HttpContext context, int estado, string titulo, string detalle)
    {
        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = estado;
        var problema = new ProblemDetails { Status = estado, Title = titulo, Detail = detalle, Instance = context.Request.Path };
        await context.Response.WriteAsJsonAsync(problema, (JsonSerializerOptions?)null, "application/problem+json");
    }
}
