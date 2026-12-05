using Reservas.Application.Seguridad;

namespace Reservas.Api.Contracts;

public sealed record UsuarioSesionDto(int Id, string Email, string NombreCompleto, string Rol);

/// <summary>Respuesta del login: token + datos del usuario + permisos efectivos (para armar el menú del cliente).</summary>
public sealed record LoginRespuesta(string Token, DateTime ExpiraUtc, UsuarioSesionDto Usuario, IReadOnlyList<string> Permisos);

public sealed record RolResumenDto(string Nombre, string Descripcion, int TotalPermisos, int TotalCatalogo, bool Bloqueado);

public sealed record PermisoRolDto(string Nombre, string Accion, string? Descripcion, bool Asignado);

public sealed record ModuloPermisosDto(string Modulo, IReadOnlyList<PermisoRolDto> Permisos);

public sealed record RolPermisosDto(string Rol, bool Bloqueado, IReadOnlyList<ModuloPermisosDto> Modulos);

public sealed record CambioPermisosDto(string Rol, IReadOnlyList<string> Agregados, IReadOnlyList<string> Quitados);
