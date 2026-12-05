using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Usuario del sistema (administrador, propietario de restaurante o cliente). El correo es el inicio de sesión.</summary>
public class Usuario : EntidadBase
{
    /// <summary>Intentos fallidos consecutivos que bloquean la cuenta.</summary>
    public const int MaxIntentosFallidos = 5;

    /// <summary>Tiempo que dura el bloqueo temporal.</summary>
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private Usuario()
    {
        Email = string.Empty;
        NombreCompleto = string.Empty;
        PasswordHash = string.Empty;
    }

    public Usuario(string email, string nombreCompleto, string passwordHash, Rol rol, string? telefono = null)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new DomainException("El correo es obligatorio.");
        if (!email.Contains('@')) throw new DomainException("El correo no es válido.");
        if (string.IsNullOrWhiteSpace(nombreCompleto)) throw new DomainException("El nombre completo es obligatorio.");
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new DomainException("La contraseña es obligatoria.");
        if (!Enum.IsDefined(typeof(Rol), rol)) throw new DomainException("El rol no es válido.");

        Email = email.Trim().ToLowerInvariant();
        NombreCompleto = nombreCompleto.Trim();
        PasswordHash = passwordHash;
        Rol = rol;
        Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        Activo = true;
    }

    public string Email { get; private set; }
    public string NombreCompleto { get; private set; }
    public string? Telefono { get; private set; }
    public string PasswordHash { get; private set; }
    public Rol Rol { get; private set; }
    public bool Activo { get; private set; }

    /// <summary>Intentos fallidos de inicio de sesión desde el último acceso correcto.</summary>
    public int IntentosFallidos { get; private set; }

    /// <summary>Si tiene valor y es futura, la cuenta está bloqueada hasta esa hora (UTC).</summary>
    public DateTime? BloqueadoHastaUtc { get; private set; }

    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;

    public void Actualizar(string nombreCompleto, Rol rol)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto)) throw new DomainException("El nombre completo es obligatorio.");
        if (!Enum.IsDefined(typeof(Rol), rol)) throw new DomainException("El rol no es válido.");

        NombreCompleto = nombreCompleto.Trim();
        Rol = rol;
    }

    public void CambiarPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new DomainException("La contraseña es obligatoria.");
        PasswordHash = passwordHash;
    }

    public bool EstaBloqueado(DateTime ahoraUtc) => BloqueadoHastaUtc.HasValue && BloqueadoHastaUtc.Value > ahoraUtc;

    public int MinutosDeBloqueoRestantes(DateTime ahoraUtc)
        => EstaBloqueado(ahoraUtc) ? (int)Math.Ceiling((BloqueadoHastaUtc!.Value - ahoraUtc).TotalMinutes) : 0;

    /// <summary>Cuenta un intento fallido; al llegar al máximo bloquea la cuenta por <see cref="DuracionBloqueo"/>.</summary>
    public void RegistrarIntentoFallido(DateTime ahoraUtc)
    {
        // Un bloqueo ya vencido reinicia el conteo.
        if (BloqueadoHastaUtc.HasValue && BloqueadoHastaUtc.Value <= ahoraUtc)
        {
            BloqueadoHastaUtc = null;
            IntentosFallidos = 0;
        }

        IntentosFallidos++;
        if (IntentosFallidos >= MaxIntentosFallidos)
        {
            BloqueadoHastaUtc = ahoraUtc + DuracionBloqueo;
            IntentosFallidos = 0;
        }
    }

    /// <summary>Limpia el conteo tras un acceso correcto. Devuelve true si hubo algo que limpiar.</summary>
    public bool RegistrarAccesoExitoso()
    {
        if (IntentosFallidos == 0 && BloqueadoHastaUtc is null) return false;
        IntentosFallidos = 0;
        BloqueadoHastaUtc = null;
        return true;
    }

    public void Desbloquear()
    {
        IntentosFallidos = 0;
        BloqueadoHastaUtc = null;
    }
}
