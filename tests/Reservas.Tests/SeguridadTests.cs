using Reservas.Application.Seguridad;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>Registro, inicio de sesión y catálogo de permisos.</summary>
public class SeguridadTests
{
    private readonly UsuariosFalsos _usuarios = new();
    private readonly UnidadTrabajoFalsa _uow = new();

    private AuthService Auth() => new(_usuarios, new HasherFalso(), _uow);

    [Fact]
    public async Task Registro_Normal_CreaUnCliente()
    {
        var u = await Auth().RegistrarAsync("Ana", "ANA@correo.com", null, "Clave1234", esPropietario: false);
        Assert.Equal(Roles.Cliente, u.Rol);
        Assert.Equal("ana@correo.com", u.Email);
    }

    [Fact]
    public async Task Registro_ComoPropietario_CreaUnPropietario_NuncaUnAdministrador()
    {
        var u = await Auth().RegistrarAsync("Pedro", "pedro@correo.com", "809-555-0000", "Clave1234", esPropietario: true);
        Assert.Equal(Roles.Propietario, u.Rol);
        Assert.NotEqual(Roles.Administrador, u.Rol);
    }

    [Fact]
    public async Task Registro_ConContrasenaCorta_Falla()
        => await Assert.ThrowsAsync<DomainException>(() => Auth().RegistrarAsync("Ana", "ana@correo.com", null, "corta", false));

    [Fact]
    public async Task Registro_ConCorreoRepetido_Falla()
    {
        await Auth().RegistrarAsync("Ana", "ana@correo.com", null, "Clave1234", false);
        await Assert.ThrowsAsync<DomainException>(() => Auth().RegistrarAsync("Otra Ana", "ANA@correo.com", null, "Clave1234", false));
    }

    [Fact]
    public async Task Login_Correcto_Y_Incorrecto()
    {
        await Auth().RegistrarAsync("Ana", "ana@correo.com", null, "Clave1234", false);

        Assert.NotNull(await Auth().AutenticarAsync("  ANA@correo.com ", "Clave1234"));
        Assert.Null(await Auth().AutenticarAsync("ana@correo.com", "otra-clave"));
        Assert.Null(await Auth().AutenticarAsync("nadie@correo.com", "Clave1234"));
    }

    [Fact]
    public async Task TrasCincoIntentosFallidos_LaCuentaSeBloquea()
    {
        await Auth().RegistrarAsync("Ana", "ana@correo.com", null, "Clave1234", false);

        for (var i = 0; i < Usuario.MaxIntentosFallidos - 1; i++)
            Assert.Null(await Auth().AutenticarAsync("ana@correo.com", "mala"));

        await Assert.ThrowsAsync<DomainException>(() => Auth().AutenticarAsync("ana@correo.com", "mala"));
        // aun con la clave correcta, sigue bloqueada
        await Assert.ThrowsAsync<DomainException>(() => Auth().AutenticarAsync("ana@correo.com", "Clave1234"));
    }

    [Fact]
    public void ElAdministrador_TieneTodosLosPermisos_Y_ElClienteSoloLosSuyos()
    {
        Assert.Equal(Permisos.Catalogo.Count, Permisos.PorDefecto(Rol.Administrador).Count);

        var cliente = Permisos.PorDefecto(Rol.Cliente);
        Assert.Contains(Permisos.ReservasCrear, cliente);
        Assert.DoesNotContain(Permisos.ReservasGestionar, cliente);
        Assert.DoesNotContain(Permisos.UsuariosEditar, cliente);
    }

    [Fact]
    public void ElPropietario_GestionaReservas_PeroNoUsuariosNiAuditoria()
    {
        var propietario = Permisos.PorDefecto(Rol.Propietario);
        Assert.Contains(Permisos.ReservasGestionar, propietario);
        Assert.Contains(Permisos.MesasEditar, propietario);
        Assert.DoesNotContain(Permisos.UsuariosVer, propietario);
        Assert.DoesNotContain(Permisos.AuditoriaVer, propietario);
        Assert.DoesNotContain(Permisos.ReservasCrear, propietario);
    }

    [Fact]
    public void TodosLosPermisosPorDefecto_ExistenEnElCatalogo()
    {
        var nombres = Permisos.Catalogo.Select(p => p.Nombre).ToHashSet();
        foreach (var rol in Enum.GetValues<Rol>())
            foreach (var permiso in Permisos.PorDefecto(rol))
                Assert.Contains(permiso, nombres);
    }

    [Fact]
    public void ElRegistroDeCorreos_LoVenElAdministradorYElPropietario_PeroNoElCliente()
    {
        Assert.Contains(Permisos.NotificacionesVer, Permisos.PorDefecto(Rol.Administrador));
        Assert.Contains(Permisos.NotificacionesVer, Permisos.PorDefecto(Rol.Propietario));
        Assert.DoesNotContain(Permisos.NotificacionesVer, Permisos.PorDefecto(Rol.Cliente));
    }
}
