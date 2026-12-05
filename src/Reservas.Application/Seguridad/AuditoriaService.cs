using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

/// <summary>
/// Registra eventos de negocio en la bitácora (inicios de sesión, cambios de permisos...).
/// Los cambios de datos se registran solos (campo por campo) con el interceptor de Infrastructure.
/// </summary>
public class AuditoriaService
{
    private readonly IAuditoriaRepositorio _repositorio;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _uow;

    public AuditoriaService(IAuditoriaRepositorio repositorio, IUsuarioActual usuario, IUnitOfWork uow)
    {
        _repositorio = repositorio;
        _usuario = usuario;
        _uow = uow;
    }

    public async Task RegistrarAsync(string accion, string entidad, string? entidadId = null, string? detalle = null,
        string? usuarioNombre = null, int? usuarioId = null, CancellationToken ct = default)
    {
        var registro = AuditLog.Crear(DateTime.UtcNow, usuarioId ?? _usuario.Id, usuarioNombre ?? _usuario.Nombre,
            accion, entidad, entidadId, null, null, detalle);
        await _repositorio.AgregarAsync(registro, ct);
        await _uow.GuardarCambiosAsync(ct);
    }
}
