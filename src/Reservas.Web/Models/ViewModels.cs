using System.ComponentModel.DataAnnotations;
using Reservas.Application.Listados;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Domain.Entities;

namespace Reservas.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Escriba su correo.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escriba su contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Mantiene la sesión abierta 7 días en lugar de cerrarla al terminar la visita.</summary>
    [Display(Name = "Recordar mi sesión")]
    public bool RecordarSesion { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegistroViewModel
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(120)]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [StringLength(120)]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Teléfono (opcional)")]
    public string? Telefono { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmarPassword { get; set; }

    [Display(Name = "Tengo un restaurante y quiero administrar sus reservas")]
    public bool EsPropietario { get; set; }
}

public class RestauranteFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120)]
    [Display(Name = "Nombre del restaurante")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [StringLength(200)]
    [Display(Name = "Dirección")]
    public string Direccion { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(2000)]
    [Display(Name = "Menú (un plato por línea)")]
    public string? Menu { get; set; }

    [Required(ErrorMessage = "La hora de apertura es obligatoria.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use el formato HH:mm.")]
    [Display(Name = "Hora de apertura")]
    public string HoraApertura { get; set; } = "11:00";

    [Required(ErrorMessage = "La hora de cierre es obligatoria.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use el formato HH:mm.")]
    [Display(Name = "Hora de cierre")]
    public string HoraCierre { get; set; } = "22:00";

    [Range(30, 240, ErrorMessage = "La duración debe estar entre 30 y 240 minutos.")]
    [Display(Name = "Duración de cada reserva (minutos)")]
    public int DuracionReservaMinutos { get; set; } = 90;
}

public class MesaFormViewModel
{
    [Required(ErrorMessage = "El número o nombre de la mesa es obligatorio.")]
    [StringLength(20)]
    [Display(Name = "Número o nombre")]
    public string Numero { get; set; } = string.Empty;

    [Range(1, 50, ErrorMessage = "La capacidad debe estar entre 1 y 50 personas.")]
    [Display(Name = "Capacidad")]
    public int Capacidad { get; set; } = 4;
}

public class MesasViewModel
{
    public RestauranteDto Restaurante { get; set; } = null!;
    public MesaFormViewModel Nueva { get; set; } = new();
}

public class ReservaFormViewModel
{
    public int RestauranteId { get; set; }

    [Required(ErrorMessage = "La fecha es obligatoria.")]
    [Display(Name = "Fecha")]
    public DateOnly? Fecha { get; set; }

    [Required(ErrorMessage = "La hora es obligatoria.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use el formato HH:mm.")]
    [Display(Name = "Hora")]
    public string Hora { get; set; } = "20:00";

    [Range(1, 30, ErrorMessage = "El número de personas debe estar entre 1 y 30.")]
    [Display(Name = "Número de personas")]
    public int NumeroPersonas { get; set; } = 2;

    [StringLength(500)]
    [Display(Name = "Comentarios (opcional)")]
    public string? Comentarios { get; set; }

    public RestauranteDto? Restaurante { get; set; }
}

public class NotificacionesViewModel
{
    public Pagina<NotificacionDto> Pagina { get; set; } = Pagina<NotificacionDto>.Vacia();
    public string? Estado { get; set; }
    public string? Texto { get; set; }
}

public class PanelReservasViewModel
{
    public Pagina<ReservaDto> Pagina { get; set; } = Pagina<ReservaDto>.Vacia();
    public string? Estado { get; set; }
    public DateOnly? Fecha { get; set; }
    public string? Texto { get; set; }
}

/// <summary>Listado genérico con búsqueda y paginación (productos, suplidores...).</summary>
public class ListadoViewModel<T>
{
    public Pagina<T> Pagina { get; set; } = Pagina<T>.Vacia();
    public string? Texto { get; set; }
}

/// <summary>Datos que necesita el control de paginación (conserva los filtros al cambiar de página).</summary>
public class PaginacionViewModel
{
    public string Accion { get; init; } = "Index";
    public string Controlador { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string?> Filtros { get; init; } = new Dictionary<string, string?>();
    public int PaginaActual { get; init; } = 1;
    public int TotalPaginas { get; init; } = 1;
    public int Desde { get; init; }
    public int Hasta { get; init; }
    public int Total { get; init; }

    public static PaginacionViewModel De<T>(Pagina<T> pagina, string accion, string controlador,
        IReadOnlyDictionary<string, string?>? filtros = null)
        => new()
        {
            Accion = accion,
            Controlador = controlador,
            Filtros = filtros ?? new Dictionary<string, string?>(),
            PaginaActual = pagina.PaginaActual,
            TotalPaginas = pagina.TotalPaginas,
            Desde = pagina.Desde,
            Hasta = pagina.Hasta,
            Total = pagina.TotalRegistros
        };
}

public class UsuarioFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [StringLength(120)]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(120)]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Seleccione el rol.")]
    public string Rol { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [Display(Name = "Contraseña")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmarPassword { get; set; }

    public IReadOnlyList<string> RolesDisponibles { get; set; } = Array.Empty<string>();
}

public class UsuarioPasswordViewModel
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [Display(Name = "Nueva contraseña")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmarPassword { get; set; }
}

public class RolResumenViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int TotalPermisos { get; set; }
    public int TotalCatalogo { get; set; }
    public bool Bloqueado { get; set; }
}

public class PermisoItemViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Marcado { get; set; }
}

public class ModuloPermisosViewModel
{
    public string Modulo { get; set; } = string.Empty;
    public List<PermisoItemViewModel> Permisos { get; set; } = new();
}

public class RolPermisosViewModel
{
    public string Rol { get; set; } = string.Empty;
    public bool Bloqueado { get; set; }
    public List<ModuloPermisosViewModel> Modulos { get; set; } = new();
}

public class AuditoriaListadoViewModel
{
    public Pagina<AuditLogDto> Pagina { get; set; } = Pagina<AuditLogDto>.Vacia(25);
    public string? Texto { get; set; }
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
}
