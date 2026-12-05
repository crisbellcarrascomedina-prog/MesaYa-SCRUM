using Reservas.Application.Abstractions;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

/// <summary>Inicio de sesión, registro y alta de usuarios.</summary>
public class AuthService
{
    public const int LongitudMinimaPassword = 8;

    private readonly IUsuarioRepositorio _usuarios;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public AuthService(IUsuarioRepositorio usuarios, IPasswordHasher hasher, IUnitOfWork uow)
    {
        _usuarios = usuarios;
        _hasher = hasher;
        _uow = uow;
    }

    /// <summary>
    /// Devuelve el usuario si las credenciales son correctas y está activo; si no, null.
    /// Tras <see cref="Usuario.MaxIntentosFallidos"/> intentos fallidos la cuenta se bloquea temporalmente
    /// y se lanza <see cref="DomainException"/> con el tiempo restante.
    /// </summary>
    public async Task<UsuarioDto?> AutenticarAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return null;

        var usuario = await _usuarios.ObtenerPorEmailAsync(Normalizar(email), ct);
        if (usuario is null || !usuario.Activo) return null;

        var ahora = DateTime.UtcNow;
        if (usuario.EstaBloqueado(ahora)) throw CuentaBloqueada(usuario, ahora);

        if (!_hasher.Verificar(usuario.PasswordHash, password))
        {
            usuario.RegistrarIntentoFallido(ahora);
            await _uow.GuardarCambiosAsync(ct);
            if (usuario.EstaBloqueado(ahora)) throw CuentaBloqueada(usuario, ahora);
            return null;
        }

        if (usuario.RegistrarAccesoExitoso()) await _uow.GuardarCambiosAsync(ct);
        return UsuarioDto.Desde(usuario);
    }

    private static DomainException CuentaBloqueada(Usuario usuario, DateTime ahora)
        => new($"La cuenta está bloqueada temporalmente por intentos fallidos. Intente de nuevo en {usuario.MinutosDeBloqueoRestantes(ahora)} minuto(s).");

    /// <summary>
    /// Registro público: solo permite los roles Cliente y Propietario. El rol Administrador nunca se obtiene
    /// registrándose (lo asigna otro administrador desde Usuarios).
    /// </summary>
    public Task<UsuarioDto> RegistrarAsync(string nombreCompleto, string email, string? telefono, string password, bool esPropietario,
        CancellationToken ct = default)
        => CrearUsuarioAsync(email, nombreCompleto, password, esPropietario ? Roles.Propietario : Roles.Cliente, telefono, ct);

    public async Task<UsuarioDto> CrearUsuarioAsync(string email, string nombreCompleto, string password, string rol,
        string? telefono = null, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(password) || password.Length < LongitudMinimaPassword)
            throw new DomainException($"La contraseña debe tener al menos {LongitudMinimaPassword} caracteres.");
        if (!Enum.TryParse<Rol>(rol, ignoreCase: true, out var rolValido) || !Enum.IsDefined(typeof(Rol), rolValido))
            throw new DomainException("El rol no es válido.");
        if (string.IsNullOrWhiteSpace(email)) throw new DomainException("El correo es obligatorio.");
        if (await _usuarios.ObtenerPorEmailAsync(Normalizar(email), ct) is not null)
            throw new DomainException("Ya existe un usuario con ese correo.");

        var usuario = new Usuario(email, nombreCompleto, _hasher.Hash(password), rolValido, telefono);
        await _usuarios.AgregarAsync(usuario, ct);
        await _uow.GuardarCambiosAsync(ct);
        return UsuarioDto.Desde(usuario);
    }

    private static string Normalizar(string email) => email.Trim().ToLowerInvariant();
}
