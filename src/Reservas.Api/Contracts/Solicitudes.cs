using System.ComponentModel.DataAnnotations;

namespace Reservas.Api.Contracts;

// Cuerpos de las peticiones. Las reglas de negocio (horarios, capacidades, estados) las valida el dominio;
// aquí solo se exigen los campos obligatorios para devolver 400 con un mensaje claro.

public sealed class LoginSolicitud
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class RegistroSolicitud
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>true = propietario de restaurante; false = cliente. Nunca se puede registrar un administrador.</summary>
    public bool EsPropietario { get; set; }
}

public sealed class RestauranteSolicitud
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    public string Direccion { get; set; } = string.Empty;

    public string? Descripcion { get; set; }
    public string? Telefono { get; set; }

    /// <summary>Un plato por línea.</summary>
    public string? Menu { get; set; }

    /// <summary>Formato HH:mm.</summary>
    [Required(ErrorMessage = "La hora de apertura es obligatoria.")]
    public string HoraApertura { get; set; } = "11:00";

    /// <summary>Formato HH:mm.</summary>
    [Required(ErrorMessage = "La hora de cierre es obligatoria.")]
    public string HoraCierre { get; set; } = "22:00";

    public int DuracionReservaMinutos { get; set; } = 90;
}

public sealed class MesaSolicitud
{
    [Required(ErrorMessage = "El número de la mesa es obligatorio.")]
    public string Numero { get; set; } = string.Empty;

    public int Capacidad { get; set; }
}

public sealed class ReservaSolicitud
{
    public int RestauranteId { get; set; }

    /// <summary>Formato yyyy-MM-dd.</summary>
    public DateOnly Fecha { get; set; }

    /// <summary>Formato HH:mm.</summary>
    [Required(ErrorMessage = "La hora es obligatoria.")]
    public string Hora { get; set; } = string.Empty;

    public int NumeroPersonas { get; set; }
    public string? Comentarios { get; set; }
}

public sealed class RechazoSolicitud
{
    public string? Motivo { get; set; }
}

public sealed class EstadoSolicitud
{
    public bool Activo { get; set; }
}

public sealed class UsuarioCrearSolicitud
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Administrador, Propietario o Cliente.</summary>
    [Required(ErrorMessage = "El rol es obligatorio.")]
    public string Rol { get; set; } = string.Empty;
}

public sealed class UsuarioEditarSolicitud
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio.")]
    public string Rol { get; set; } = string.Empty;
}

public sealed class PasswordSolicitud
{
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class PermisosRolSolicitud
{
    /// <summary>Nombres exactos (Modulo.Accion) que debe tener el rol; lo que no se envíe se quita.</summary>
    public List<string> Permisos { get; set; } = new();
}
