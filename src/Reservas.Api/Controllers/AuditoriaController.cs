using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Listados;
using Reservas.Application.Seguridad;

namespace Reservas.Api.Controllers;

/// <summary>Bitácora de auditoría: quién cambió qué, cuándo y con qué valor anterior y nuevo.</summary>
[ApiController]
[Route("api/auditoria")]
[Authorize(Policy = Permisos.AuditoriaVer)]
public class AuditoriaController : ControllerBase
{
    private readonly ListadosService _listados;

    public AuditoriaController(ListadosService listados) => _listados = listados;

    /// <summary>Por defecto muestra los últimos 7 días. El texto busca por usuario, acción, entidad o campo.</summary>
    [HttpGet]
    public async Task<ActionResult<Pagina<AuditLogDto>>> Listar(DateOnly? desde, DateOnly? hasta, string? texto,
        int? pagina, int? tamano, CancellationToken ct)
    {
        var fin = hasta ?? DateOnly.FromDateTime(DateTime.Now);
        var inicio = desde ?? fin.AddDays(-6);
        return Ok(await _listados.AuditoriaAsync(inicio, fin, texto, pagina, tamano, ct));
    }
}
