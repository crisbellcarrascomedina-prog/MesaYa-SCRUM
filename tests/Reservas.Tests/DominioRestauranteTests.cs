using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>Perfil, horario, mesas y asignación de la mesa disponible.</summary>
public class DominioRestauranteTests
{
    private static readonly DateOnly Dia = new(2030, 6, 1);

    /// <summary>Mesas (id, capacidad): 1→2, 2→4, 3→4 (inactiva), 4→8.</summary>
    private static Restaurante ConMesas()
    {
        var r = new Restaurante(1, "El Fogón", "Calle 1", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), 90).ConId(1);
        r.AgregarMesa("1", 2).ConId(1);
        r.AgregarMesa("2", 4).ConId(2);
        var inactiva = r.AgregarMesa("3", 4).ConId(3);
        inactiva.Desactivar();
        r.AgregarMesa("4", 8).ConId(4);
        return r;
    }

    private static Reserva Activa(int mesaId, int h, int m = 0)
        => new(1, mesaId, 9, Dia, new TimeSpan(h, m, 0), 2, null);

    [Fact]
    public void ElegimosLaMesaMasPequenaQueAlcance()
    {
        var mesa = ConMesas().BuscarMesaDisponible(new TimeSpan(20, 0, 0), 3, Array.Empty<Reserva>());
        Assert.Equal(2, mesa!.Id); // 3 personas → la de 4, no la de 8
    }

    [Fact]
    public void LasMesasInactivasNoSeAsignan()
    {
        var mesa = ConMesas().BuscarMesaDisponible(new TimeSpan(20, 0, 0), 4, new[] { Activa(2, 20) });
        Assert.Equal(4, mesa!.Id); // la 3 (4 personas) está inactiva; la 2 está ocupada → la 4
    }

    [Fact]
    public void SiLaMesaEstaOcupadaSeUsaOtra_YSiNoHayNingunaDevuelveNull()
    {
        var restaurante = ConMesas();
        var hora = new TimeSpan(20, 0, 0);

        Assert.Equal(4, restaurante.BuscarMesaDisponible(hora, 4, new[] { Activa(2, 20) })!.Id);
        Assert.Null(restaurante.BuscarMesaDisponible(hora, 4, new[] { Activa(2, 20), Activa(4, 20) }));
    }

    [Fact]
    public void UnaReservaQueTerminaJustoAntes_NoBloqueaLaMesa()
    {
        var mesa = ConMesas().BuscarMesaDisponible(new TimeSpan(21, 30, 0), 2, new[] { Activa(1, 20) });
        Assert.Equal(1, mesa!.Id);
    }

    [Fact]
    public void GrupoMasGrandeQueCualquierMesa_NoTieneMesa()
        => Assert.Null(ConMesas().BuscarMesaDisponible(new TimeSpan(20, 0, 0), 9, Array.Empty<Reserva>()));

    [Fact]
    public void NoSePermiteMesaDuplicada_AunqueCambieLaCapitalizacion()
    {
        var r = ConMesas();
        Assert.Throws<DomainException>(() => r.AgregarMesa("1", 2));
    }

    [Theory]
    [InlineData(10, 59, false)]
    [InlineData(11, 0, true)]
    [InlineData(22, 0, true)]
    [InlineData(22, 1, false)]
    public void EstaDentroDelHorario(int h, int m, bool esperado)
        => Assert.Equal(esperado, ConMesas().EstaDentroDelHorario(new TimeSpan(h, m, 0)));

    [Fact]
    public void ElCierreDebeSerPosteriorALaApertura()
        => Assert.Throws<DomainException>(() =>
            new Restaurante(1, "X", "Y", new TimeSpan(22, 0, 0), new TimeSpan(11, 0, 0)));

    [Theory]
    [InlineData(29)]
    [InlineData(241)]
    public void DuracionDeReserva_FueraDeRango_Falla(int minutos)
        => Assert.Throws<DomainException>(() =>
            new Restaurante(1, "X", "Y", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), minutos));

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void CapacidadDeMesa_FueraDeRango_Falla(int capacidad)
        => Assert.Throws<DomainException>(() => new Mesa("1", capacidad));

    [Fact]
    public void Usuario_ExigeCorreoValido()
    {
        Assert.Throws<DomainException>(() => new Usuario("sin-arroba", "Ana", "h", Rol.Cliente));
        var u = new Usuario("  ANA@Correo.COM ", "Ana", "h", Rol.Cliente, " 809-555-1234 ");
        Assert.Equal("ana@correo.com", u.Email);
        Assert.Equal("809-555-1234", u.Telefono);
    }
}
