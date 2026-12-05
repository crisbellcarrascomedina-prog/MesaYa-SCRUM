using Reservas.Application.Abstractions;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

public sealed record UsuarioAdminDto(int Id, string Email, string NombreCompleto, string Rol, bool Activo,
    DateTime? BloqueadoHastaUtc, DateTime CreadoUtc)
{
    public bool Bloqueado => BloqueadoHastaUtc.HasValue && BloqueadoHastaUtc.Value > DateTime.UtcNow;

    public static UsuarioAdminDto Desde(Usuario u)
        => new(u.Id, u.Email, u.NombreCompleto, u.Rol.ToString(), u.Activo, u.BloqueadoHastaUtc, u.CreadoUtc);
}

/// <summary>Administración de usuarios: edición, activación, contraseña y desbloqueo.</summary>
public class UsuarioAdminService
{
    public const int LongitudMinimaPassword = 8;

    private readonly IUsuarioRepositorio _usuarios;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public UsuarioAdminService(IUsuarioRepositorio usuarios, IPasswordHasher hasher, IUnitOfWork uow)
    {
        _usuarios = usuarios;
        _hasher = hasher;
        _uow = uow;
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(CancellationToken ct = default)
        => (await _usuarios.ListarUsuariosAsync(ct))
            .OrderBy(u => u.Email)
            .Select(UsuarioAdminDto.Desde)
            .ToList();

    public async Task<UsuarioAdminDto> ObtenerAsync(int id, CancellationToken ct = default)
        => UsuarioAdminDto.Desde(await Cargar(id, ct));

    /// <summary>Cambia nombre y rol. Debe quedar siempre al menos un administrador activo.</summary>
    public async Task<UsuarioAdminDto> ActualizarAsync(int id, string nombreCompleto, string rol, CancellationToken ct = default)
    {
        var usuario = await Cargar(id, ct);
        if (!Enum.TryParse<Rol>(rol, ignoreCase: true, out var nuevoRol) || !Enum.IsDefined(typeof(Rol), nuevoRol))
            throw new DomainException("El rol no es válido.");

        if (usuario.Rol == Rol.Administrador && nuevoRol != Rol.Administrador)
            await ExigirOtroAdministradorActivoAsync(id, ct);

        usuario.Actualizar(nombreCompleto, nuevoRol);
        await _uow.GuardarCambiosAsync(ct);
        return UsuarioAdminDto.Desde(usuario);
    }

    /// <summary>Activa o desactiva la cuenta. No se puede desactivar la propia ni al último administrador.</summary>
    public async Task CambiarEstadoAsync(int id, bool activo, int usuarioActualId, CancellationToken ct = default)
    {
        var usuario = await Cargar(id, ct);
        if (!activo)
        {
            if (id == usuarioActualId) throw new DomainException("No puede desactivar su propia cuenta.");
            if (usuario.Rol == Rol.Administrador) await ExigirOtroAdministradorActivoAsync(id, ct);
            usuario.Desactivar();
        }
        else
        {
            usuario.Activar();
        }

        await _uow.GuardarCambiosAsync(ct);
    }

    /// <summary>Asigna una contraseña nueva y desbloquea la cuenta.</summary>
    public async Task RestablecerPasswordAsync(int id, string nuevaPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(nuevaPassword) || nuevaPassword.Length < LongitudMinimaPassword)
            throw new DomainException($"La contraseña debe tener al menos {LongitudMinimaPassword} caracteres.");

        var usuario = await Cargar(id, ct);
        usuario.CambiarPasswordHash(_hasher.Hash(nuevaPassword));
        usuario.Desbloquear();
        await _uow.GuardarCambiosAsync(ct);
    }

    public async Task DesbloquearAsync(int id, CancellationToken ct = default)
    {
        var usuario = await Cargar(id, ct);
        usuario.Desbloquear();
        await _uow.GuardarCambiosAsync(ct);
    }

    private async Task<Usuario> Cargar(int id, CancellationToken ct)
        => await _usuarios.ObtenerPorIdAsync(id, ct) ?? throw new KeyNotFoundException($"Usuario {id} no encontrado.");

    private async Task ExigirOtroAdministradorActivoAsync(int excluirId, CancellationToken ct)
    {
        var usuarios = await _usuarios.ListarUsuariosAsync(ct);
        if (!usuarios.Any(u => u.Id != excluirId && u.Rol == Rol.Administrador && u.Activo))
            throw new DomainException("Debe quedar al menos un administrador activo.");
    }
}
