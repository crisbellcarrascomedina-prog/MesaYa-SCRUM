using Microsoft.Extensions.Logging.Abstractions;
using Reservas.Application;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Application.Restaurantes;
using Reservas.Domain.Common;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>Casos de uso con repositorios en memoria: reglas de fecha/horario, asignación, propiedad y correos.</summary>
public class ServiciosReservasTests
{
    // "Hoy" para el reloj: 1 jun 2030, 15:00.
    private static readonly DateTime Ahora = new(2030, 6, 1, 15, 0, 0);
    private static readonly DateOnly Hoy = new(2030, 6, 1);
    private static readonly DateOnly Manana = new(2030, 6, 2);

    private readonly RestaurantesFalsos _restaurantes = new();
    private readonly ReservasFalsas _reservas;
    private readonly UnidadTrabajoFalsa _uow = new();
    private readonly NotificadorFalso _notificador = new();
    private readonly CorreoFalso _correo = new();
    private readonly NotificacionesFalsas _registro = new();
    private readonly RelojFijo _reloj = new(Ahora);
    private readonly Usuario _cliente;
    private readonly Usuario _clienteOtro;
    private readonly Usuario _duenoUno;
    private readonly Usuario _duenoDos;

    // Propietario 10 → restaurante 1 con mesas 1 (2 pers.) y 2 (4 pers.). Propietario 11 → restaurante 2.
    public ServiciosReservasTests()
    {
        _cliente = new Usuario("ana@correo.com", "Ana <script>", "h", Rol.Cliente).ConId(20);
        _clienteOtro = new Usuario("luis@correo.com", "Luis", "h", Rol.Cliente).ConId(21);

        var r1 = new Restaurante(10, "El Fogón", "Calle 1", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), 90);
        _restaurantes.AgregarAsync(r1).Wait();
        r1.AgregarMesa("1", 2).ConId(1);
        r1.AgregarMesa("2", 4).ConId(2);

        var r2 = new Restaurante(11, "La Esquina", "Calle 2", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), 90);
        _restaurantes.AgregarAsync(r2).Wait();
        r2.AgregarMesa("A", 4).ConId(3);

        _duenoUno = new Usuario("dueno1@correo.com", "Dueño Uno", "h", Rol.Propietario).ConId(10);
        _duenoDos = new Usuario("dueno2@correo.com", "Dueño Dos", "h", Rol.Propietario).ConId(11);
        _reservas = new ReservasFalsas(_restaurantes, _cliente, _clienteOtro, _duenoUno, _duenoDos);
    }

    private NotificacionesService Notif() => new(_correo, _registro, _reservas, _uow, _reloj, NullLogger<NotificacionesService>.Instance);
    private ReservaService Servicio() => new(_restaurantes, _reservas, new EjecutorFalso(), _uow, _notificador, Notif(), _reloj);
    private GestionReservasService Gestion() => new(_restaurantes, _reservas, _uow, Notif(), _notificador, _reloj);
    private RestauranteService Restaurantes() => new(_restaurantes, _reservas, _uow, _reloj);

    // ---------------- Crear reserva ----------------

    [Fact]
    public async Task Crear_AsignaLaMesaMasPequena_QuedaPendiente_Y_Notifica()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, "  Cumpleaños ");

        Assert.Equal(EstadoReserva.Pendiente, dto.Estado);
        Assert.Equal("1", dto.Mesa); // 2 personas → la mesa de 2
        Assert.Equal("Cumpleaños", dto.Comentarios);
        Assert.Contains("nueva:1", _notificador.Eventos);
        Assert.True(_uow.Guardados >= 1);
    }

    [Fact]
    public async Task Crear_EnFechaPasada_Falla()
        => await Assert.ThrowsAsync<DomainException>(() => Servicio().CrearAsync(20, 1, new DateOnly(2030, 5, 31), new TimeSpan(20, 0, 0), 2, null));

    [Fact]
    public async Task Crear_HoyEnUnaHoraQueYaPaso_Falla()
        => await Assert.ThrowsAsync<DomainException>(() => Servicio().CrearAsync(20, 1, Hoy, new TimeSpan(12, 0, 0), 2, null));

    [Fact]
    public async Task Crear_HoyEnUnaHoraFutura_Funciona()
    {
        var dto = await Servicio().CrearAsync(20, 1, Hoy, new TimeSpan(20, 0, 0), 2, null);
        Assert.Equal(Hoy, dto.Fecha);
    }

    [Fact]
    public async Task Crear_FueraDelHorarioDelRestaurante_Falla()
        => await Assert.ThrowsAsync<DomainException>(() => Servicio().CrearAsync(20, 1, Manana, new TimeSpan(9, 0, 0), 2, null));

    [Fact]
    public async Task Crear_SinMesasDisponibles_LanzaConflicto()
    {
        var servicio = Servicio();
        await servicio.CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 4, null);          // ocupa la mesa de 4
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => servicio.CrearAsync(21, 1, Manana, new TimeSpan(20, 30, 0), 4, null));
        Assert.Contains("No hay mesas disponibles", ex.Message);
    }

    [Fact]
    public async Task Crear_ElMismoHorarioEnOtroRestaurante_NoChoca()
    {
        var servicio = Servicio();
        await servicio.CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 4, null);
        var dto = await servicio.CrearAsync(21, 2, Manana, new TimeSpan(20, 0, 0), 4, null);
        Assert.Equal("A", dto.Mesa);
    }

    [Fact]
    public async Task Crear_RestauranteInexistente_NoEncontrado()
        => await Assert.ThrowsAsync<KeyNotFoundException>(() => Servicio().CrearAsync(20, 99, Manana, new TimeSpan(20, 0, 0), 2, null));

    // ---------------- Cancelar ----------------

    [Fact]
    public async Task Cancelar_LaReservaDeOtroCliente_NoSeEncuentra()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Servicio().CancelarAsync(clienteId: 21, dto.Id));
    }

    [Fact]
    public async Task Cancelar_LiberaLaMesa_Y_Notifica()
    {
        var servicio = Servicio();
        var primera = await servicio.CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 4, null);
        await servicio.CancelarAsync(20, primera.Id);

        var segunda = await servicio.CrearAsync(21, 1, Manana, new TimeSpan(20, 0, 0), 4, null);
        Assert.Equal("2", segunda.Mesa);
        Assert.Contains($"{EstadoReserva.Cancelada}:{primera.Id}", _notificador.Eventos);
    }

    // ---------------- Gestión (propietario) ----------------

    [Fact]
    public async Task Aprobar_EnviaCorreo_ConElTextoDelUsuarioCodificado()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null);

        _correo.Enviados.Clear();
        await Gestion().AprobarAsync(new Actor(10, false), dto.Id);

        var correo = Assert.Single(_correo.Enviados);
        Assert.Equal("ana@correo.com", correo.Para);
        Assert.Contains("aprobada", correo.Cuerpo);
        Assert.DoesNotContain("<script>", correo.Cuerpo);           // el nombre llega codificado
        Assert.Contains("&lt;script&gt;", correo.Cuerpo);
    }

    [Fact]
    public async Task Rechazar_EnviaElMotivo_Y_LiberaLaMesa()
    {
        var servicio = Servicio();
        var dto = await servicio.CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 4, null);

        _correo.Enviados.Clear();
        await Gestion().RechazarAsync(new Actor(10, false), dto.Id, "Evento privado");

        Assert.Contains("Evento privado", _correo.Enviados.Single().Cuerpo);
        var otra = await servicio.CrearAsync(21, 1, Manana, new TimeSpan(20, 0, 0), 4, null);
        Assert.Equal("2", otra.Mesa);
    }

    [Fact]
    public async Task UnPropietario_NoPuedeResponderReservasDeOtroRestaurante()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null);
        _correo.Enviados.Clear();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Gestion().AprobarAsync(new Actor(11, false), dto.Id));
        Assert.Empty(_correo.Enviados);
    }

    [Fact]
    public async Task ElAdministradorDelSistema_PuedeResponderCualquierReserva()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null);
        _correo.Enviados.Clear();
        await Gestion().AprobarAsync(new Actor(1, true), dto.Id);
        Assert.Single(_correo.Enviados);
    }

    [Fact]
    public async Task ElCorreoNoSeEnviaSiLaTransicionEsInvalida()
    {
        var dto = await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null);
        await Servicio().CancelarAsync(20, dto.Id);
        _correo.Enviados.Clear();

        await Assert.ThrowsAsync<DomainException>(() => Gestion().AprobarAsync(new Actor(10, false), dto.Id));
        Assert.Empty(_correo.Enviados);
    }

    [Fact]
    public async Task Panel_CuentaPendientes_Mesas_Y_Ocupacion()
    {
        var servicio = Servicio();
        var a = await servicio.CrearAsync(20, 1, Hoy, new TimeSpan(20, 0, 0), 2, null);
        await servicio.CrearAsync(21, 1, Hoy, new TimeSpan(20, 0, 0), 4, null);
        _correo.Enviados.Clear();
        await Gestion().AprobarAsync(new Actor(10, false), a.Id);

        var panel = await Gestion().PanelAsync(new Actor(10, false));

        Assert.Equal(2, panel.ReservasHoy.Count);
        Assert.Equal(1, panel.PendientesTotal);       // la de Luis sigue pendiente
        Assert.Equal(2, panel.TotalMesas);
        Assert.Equal(1, panel.MesasOcupadasHoy);      // solo cuenta la aprobada
        Assert.Equal(50, panel.PorcentajeOcupacion);
    }

    [Fact]
    public async Task Panel_DeUnPropietario_NoIncluyeLasReservasDeOtro()
    {
        await Servicio().CrearAsync(20, 1, Hoy, new TimeSpan(20, 0, 0), 2, null);
        var panel = await Gestion().PanelAsync(new Actor(11, false));
        Assert.Empty(panel.ReservasHoy);
    }

    // ---------------- Restaurantes y mesas ----------------

    [Fact]
    public async Task UnPropietario_NoPuedeEditarElRestauranteDeOtro()
    {
        var datos = new RestauranteDatos("Nuevo", "Dir", new TimeSpan(10, 0, 0), new TimeSpan(20, 0, 0), 60, null, null, null);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Restaurantes().ActualizarAsync(1, new Actor(11, false), datos));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Restaurantes().AgregarMesaAsync(1, new Actor(11, false), "X", 2));
    }

    [Fact]
    public async Task MisRestaurantes_SoloDevuelveLosPropios()
    {
        var lista = await Restaurantes().MisRestaurantesAsync(new Actor(10, false));
        Assert.Equal("El Fogón", Assert.Single(lista).Nombre);
    }

    [Fact]
    public async Task NoSeEliminaUnaMesaConReservasActivas()
    {
        await Servicio().CrearAsync(20, 1, Manana, new TimeSpan(20, 0, 0), 2, null); // mesa 1
        var ex = await Assert.ThrowsAsync<DomainException>(() => Restaurantes().EliminarMesaAsync(1, 1, new Actor(10, false)));
        Assert.Contains("reservas activas", ex.Message);
    }

    [Fact]
    public async Task SeEliminaUnaMesaSinReservas()
    {
        await Restaurantes().EliminarMesaAsync(1, 2, new Actor(10, false));
        var r = await Restaurantes().ObtenerAsync(1);
        Assert.Single(r.Mesas);
    }

    [Fact]
    public async Task ElPropietarioQuedaComoDuenoDelRestauranteCreado()
    {
        var datos = new RestauranteDatos("Nuevo", "Dir", new TimeSpan(10, 0, 0), new TimeSpan(20, 0, 0), 60, "d", "t", "Plato 1\nPlato 2");
        var creado = await Restaurantes().CrearAsync(new Actor(10, false), datos);
        Assert.Equal(10, creado.PropietarioId);
        Assert.Equal(2, creado.Platos.Count);
        Assert.Equal("Plato 2", creado.Platos[1]);
    }
}
