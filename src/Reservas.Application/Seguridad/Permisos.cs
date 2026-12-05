using Reservas.Domain.Entities;

namespace Reservas.Application.Seguridad;

public sealed record PermisoDef(string Nombre, string Modulo, string Descripcion);

/// <summary>
/// Catálogo de permisos Modulo.Accion. Se usan con [Authorize(Policy = Permisos.X)]: las políticas se crean al vuelo
/// (ver PermisoPolicyProvider) y el administrador ajusta qué rol tiene cada una en /Roles.
/// </summary>
public static class Permisos
{
    public const string RestaurantesCrear = "Restaurantes.Crear";
    public const string RestaurantesEditar = "Restaurantes.Editar";

    public const string MesasVer = "Mesas.Ver";
    public const string MesasEditar = "Mesas.Editar";

    public const string ReservasCrear = "Reservas.Crear";
    public const string ReservasVerPropias = "Reservas.VerPropias";
    public const string ReservasGestionar = "Reservas.Gestionar";

    public const string PanelVer = "Panel.Ver";

    public const string UsuariosVer = "Usuarios.Ver";
    public const string UsuariosCrear = "Usuarios.Crear";
    public const string UsuariosEditar = "Usuarios.Editar";

    public const string RolesVer = "Roles.Ver";
    public const string RolesEditar = "Roles.Editar";

    public const string NotificacionesVer = "Notificaciones.Ver";

    public const string AuditoriaVer = "Auditoria.Ver";

    public static readonly IReadOnlyList<PermisoDef> Catalogo = new List<PermisoDef>
    {
        new(RestaurantesCrear, "Restaurantes", "Registrar restaurantes propios"),
        new(RestaurantesEditar, "Restaurantes", "Editar el perfil, horario y menú de sus restaurantes"),

        new(MesasVer, "Mesas", "Ver las mesas de sus restaurantes"),
        new(MesasEditar, "Mesas", "Agregar, activar, desactivar y eliminar mesas"),

        new(ReservasCrear, "Reservas", "Reservar una mesa en un restaurante"),
        new(ReservasVerPropias, "Reservas", "Ver y cancelar las propias reservas"),
        new(ReservasGestionar, "Reservas", "Aprobar, rechazar y dar seguimiento a las reservas de sus restaurantes"),

        new(PanelVer, "Panel", "Ver el panel de ocupación del día"),

        new(UsuariosVer, "Usuarios", "Ver usuarios"),
        new(UsuariosCrear, "Usuarios", "Crear usuarios"),
        new(UsuariosEditar, "Usuarios", "Editar usuarios, estado y contraseñas"),

        new(RolesVer, "Roles", "Ver los permisos de cada rol"),
        new(RolesEditar, "Roles", "Cambiar los permisos de un rol"),

        new(NotificacionesVer, "Notificaciones", "Consultar el registro de correos enviados (los del propietario, solo de sus restaurantes)"),

        new(AuditoriaVer, "Auditoría", "Consultar la bitácora de auditoría"),
    };

    /// <summary>
    /// Permisos que recibe cada rol la PRIMERA vez que se crea el permiso. Después, lo que el administrador
    /// cambie en /Roles se respeta (el arranque no vuelve a agregar lo que se quitó a propósito).
    /// </summary>
    public static IReadOnlyList<string> PorDefecto(Rol rol) => rol switch
    {
        Rol.Administrador => Catalogo.Select(p => p.Nombre).ToList(),
        Rol.Propietario => new List<string>
        {
            RestaurantesCrear, RestaurantesEditar, MesasVer, MesasEditar, ReservasGestionar, PanelVer, NotificacionesVer
        },
        Rol.Cliente => new List<string> { ReservasCrear, ReservasVerPropias },
        _ => new List<string>()
    };
}
