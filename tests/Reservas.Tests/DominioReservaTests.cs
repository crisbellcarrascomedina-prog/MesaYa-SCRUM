using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>Máquina de estados de la reserva y regla de solapamiento.</summary>
public class DominioReservaTests
{
    private static Reserva Nueva(TimeSpan? hora = null)
        => new(restauranteId: 1, mesaId: 1, clienteId: 7, new DateOnly(2030, 6, 1), hora ?? new TimeSpan(20, 0, 0), 2, null);

    [Fact]
    public void NuevaReserva_EmpiezaPendiente_Y_OcupaMesa()
    {
        var r = Nueva();
        Assert.Equal(EstadoReserva.Pendiente, r.Estado);
        Assert.True(r.OcupaMesa);
    }

    [Fact]
    public void Aprobar_RegistraQuienRespondio()
    {
        var r = Nueva();
        r.Aprobar(adminId: 3);
        Assert.Equal(EstadoReserva.Aprobada, r.Estado);
        Assert.Equal(3, r.RespondidoPorId);
        Assert.NotNull(r.FechaRespuestaUtc);
    }

    [Fact]
    public void Rechazar_GuardaElMotivo_Y_LiberaLaMesa()
    {
        var r = Nueva();
        r.Rechazar(3, "  Local cerrado por evento  ");
        Assert.Equal(EstadoReserva.Rechazada, r.Estado);
        Assert.Equal("Local cerrado por evento", r.MotivoRechazo);
        Assert.False(r.OcupaMesa);
    }

    [Fact]
    public void NoSePuedeAprobarUnaReservaCancelada()
    {
        var r = Nueva();
        r.Cancelar();
        Assert.Throws<DomainException>(() => r.Aprobar(3));
    }

    [Fact]
    public void NoSePuedeAprobarDosVeces()
    {
        var r = Nueva();
        r.Aprobar(3);
        Assert.Throws<DomainException>(() => r.Aprobar(3));
        Assert.Throws<DomainException>(() => r.Rechazar(3, null));
    }

    [Fact]
    public void CicloCompleto_Aprobada_EnMesa_Completada()
    {
        var r = Nueva();
        r.Aprobar(3);
        r.MarcarEnMesa(3);
        Assert.Equal(EstadoReserva.EnMesa, r.Estado);
        Assert.True(r.OcupaMesa);
        r.Completar(3);
        Assert.Equal(EstadoReserva.Completada, r.Estado);
        Assert.False(r.OcupaMesa);
    }

    [Fact]
    public void NoShow_SoloDesdeAprobada()
    {
        var pendiente = Nueva();
        Assert.Throws<DomainException>(() => pendiente.MarcarNoShow(3));

        var aprobada = Nueva();
        aprobada.Aprobar(3);
        aprobada.MarcarNoShow(3);
        Assert.Equal(EstadoReserva.NoShow, aprobada.Estado);
    }

    [Fact]
    public void Completar_ExigeEstarEnMesa()
    {
        var r = Nueva();
        r.Aprobar(3);
        Assert.Throws<DomainException>(() => r.Completar(3));
    }

    [Fact]
    public void Cancelar_NoAplicaAReservaEnMesa()
    {
        var r = Nueva();
        r.Aprobar(3);
        r.MarcarEnMesa(3);
        Assert.Throws<DomainException>(() => r.Cancelar());
    }

    [Theory]
    [InlineData(19, 0, true)]   // empieza antes y se cruza con 20:00-21:30
    [InlineData(20, 0, true)]   // misma hora
    [InlineData(21, 0, true)]   // empieza dentro de la reserva existente
    [InlineData(21, 30, false)] // empieza justo cuando termina la existente: no hay choque
    [InlineData(18, 30, false)] // termina justo cuando empieza la existente
    public void Solapamiento_EsPorRango_NoSoloPorHoraExacta(int h, int m, bool esperado)
    {
        var existente = Nueva(new TimeSpan(20, 0, 0));
        Assert.Equal(esperado, existente.SeSolapaCon(new TimeSpan(h, m, 0), TimeSpan.FromMinutes(90)));
    }

    [Fact]
    public void ReservaCancelada_NoCuentaParaElSolapamiento()
    {
        var r = Nueva();
        r.Cancelar();
        Assert.False(r.SeSolapaCon(new TimeSpan(20, 0, 0), TimeSpan.FromMinutes(90)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void NumeroDePersonas_FueraDeRango_Falla(int personas)
        => Assert.Throws<DomainException>(() => new Reserva(1, 1, 1, new DateOnly(2030, 1, 1), new TimeSpan(12, 0, 0), personas, null));
}
