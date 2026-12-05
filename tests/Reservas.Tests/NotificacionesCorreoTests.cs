using Microsoft.Extensions.Logging.Abstractions;
using Reservas.Application;
using Reservas.Application.Abstractions;
using Reservas.Application.Notificaciones;
using Reservas.Application.Reservaciones;
using Reservas.Domain.Entities;

namespace Reservas.Tests;

/// <summary>HU-22 · Notificaciones por correo: quién recibe qué, registro de cada envío, fallos y recordatorios.</summary>
public class NotificacionesCorreoTests
{
    // "Ahora" = 1 jun 2030, 15:00 (hora local = UTC en las pruebas).
    private static readonly DateTime Ahora = new(2030, 6, 1, 15, 0, 0);
    private static readonly DateOnly Hoy = new(2030, 6, 1);
    private static readonly DateOnly Manana = new(2030, 6, 2);

    private readonly RestaurantesFalsos _restaurantes = new();
    private readonly ReservasFalsas _reservas;
    private readonly UnidadTrabajoFalsa _uow = new();
    private readonly CorreoFalso _correo = new();
    private readonly NotificacionesFalsas _registro = new();
    private readonly RelojFijo _reloj = new(Ahora);

    // Propietario 10 → restaurante 1 (mesas 1 de 2 y 2 de 4). Cliente 20.
    public NotificacionesCorreoTests()
    {
        var cliente = new Usuario("ana@correo.com", "Ana <b>Ruiz</b>", "h", Rol.Cliente, "809-555-1111").ConId(20);
        var dueno = new Usuario("dueno@correo.com", "Dueño Uno", "h", Rol.Propietario).ConId(10);

        var r1 = new Restaurante(10, "El Fogón", "Calle 1 #5", new TimeSpan(11, 0, 0), new TimeSpan(22, 0, 0), 90, null, "809-555-0100");
        _restaurantes.AgregarAsync(r1).Wait();
        r1.AgregarMesa("1", 2).ConId(1);
        r1.AgregarMesa("2", 4).ConId(2);

        _reservas = new ReservasFalsas(_restaurantes, cliente, dueno);
    }

    private NotificacionesService Notif() => new(_correo, _registro, _reservas, _uow, _reloj, NullLogger<NotificacionesService>.Instance);
    private ReservaService Servicio() => new(_restaurantes, _reservas, new EjecutorFalso(), _uow, new NotificadorFalso(), Notif(), _reloj);
    private GestionReservasService Gestion() => new(_restaurantes, _reservas, _uow, Notif(), new NotificadorFalso(), _reloj);

    private Task<ReservaDto> Crear(TimeSpan? hora = null) => Servicio().CrearAsync(20, 1, Manana, hora ?? new TimeSpan(20, 0, 0), 2, null);

    // ---------------- Solicitud recibida ----------------

    [Fact]
    public async Task AlCrearLaReserva_ElClienteRecibeLaSolicitud_Y_ElPropietarioElAviso()
    {
        await Crear();

        Assert.Equal(2, _correo.Enviados.Count);
        var alCliente = _correo.Enviados.Single(c => c.Para == "ana@correo.com");
        var alDueno = _correo.Enviados.Single(c => c.Para == "dueno@correo.com");

        Assert.Contains("pendiente", alCliente.Cuerpo);
        Assert.Contains("MesaYa", alCliente.Asunto);
        Assert.Contains("Nueva reserva", alDueno.Cuerpo);
        Assert.Contains("ana@correo.com", alDueno.Cuerpo);   // el propietario ve los datos de contacto del cliente
        Assert.Contains("809-555-1111", alDueno.Cuerpo);
    }

    [Fact]
    public async Task CadaCorreoQuedaRegistrado_ConTipoDestinatarioYReserva()
    {
        var dto = await Crear();

        Assert.Equal(2, _registro.Datos.Count);
        Assert.True(_registro.Datos.All(n => n.Estado == EstadoEnvio.Enviado && n.ReservaId == dto.Id));
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.SolicitudRecibida && n.Destinatario == "ana@correo.com");
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.NuevaReservaPropietario && n.Destinatario == "dueno@correo.com");
    }

    // ---------------- Respuesta del restaurante ----------------

    [Fact]
    public async Task AlAprobar_ElClienteRecibeLosDatosDelRestaurante()
    {
        var dto = await Crear();
        _correo.Enviados.Clear();

        await Gestion().AprobarAsync(new Actor(10, false), dto.Id);

        var correo = Assert.Single(_correo.Enviados);
        Assert.Equal("ana@correo.com", correo.Para);
        Assert.Contains("aprobada", correo.Cuerpo);
        Assert.Contains("Calle 1 #5", correo.Cuerpo);      // dirección
        Assert.Contains("809-555-0100", correo.Cuerpo);    // teléfono del restaurante
        Assert.Contains("8:00 PM", correo.Cuerpo);         // hora en formato legible
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.ReservaAprobada);
    }

    [Fact]
    public async Task AlRechazar_ElCorreoIncluyeElMotivo()
    {
        var dto = await Crear();
        _correo.Enviados.Clear();

        await Gestion().RechazarAsync(new Actor(10, false), dto.Id, "Evento privado");

        var correo = Assert.Single(_correo.Enviados);
        Assert.Contains("Evento privado", correo.Cuerpo);
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.ReservaRechazada);
    }

    [Fact]
    public async Task LosCambiosInternosDeEstado_NoGeneranCorreo()
    {
        var dto = await Crear();
        await Gestion().AprobarAsync(new Actor(10, false), dto.Id);
        _correo.Enviados.Clear();

        await Gestion().MarcarEnMesaAsync(new Actor(10, false), dto.Id);
        await Gestion().CompletarAsync(new Actor(10, false), dto.Id);

        Assert.Empty(_correo.Enviados);
    }

    // ---------------- Cancelación ----------------

    [Fact]
    public async Task AlCancelar_ElClienteRecibeConfirmacion_Y_ElPropietarioAviso()
    {
        var dto = await Crear();
        _correo.Enviados.Clear();

        await Servicio().CancelarAsync(20, dto.Id);

        Assert.Equal(2, _correo.Enviados.Count);
        Assert.Contains(_correo.Enviados, c => c.Para == "ana@correo.com" && c.Cuerpo.Contains("cancelada"));
        Assert.Contains(_correo.Enviados, c => c.Para == "dueno@correo.com" && c.Cuerpo.Contains("canceló"));
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.ReservaCancelada);
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.CancelacionPropietario);
    }

    // ---------------- Fallos: el correo nunca rompe la reserva ----------------

    [Fact]
    public async Task SiElServidorDeCorreoFalla_LaReservaSeCrea_Y_ElFalloQuedaRegistrado()
    {
        _correo.Resultado = ResultadoEnvio.Fallido("Fallo de autenticación SMTP");

        var dto = await Crear();

        Assert.Equal(EstadoReserva.Pendiente, dto.Estado);
        Assert.True(_registro.Datos.All(n => n.Estado == EstadoEnvio.Fallido));
        Assert.Equal("Fallo de autenticación SMTP", _registro.Datos[0].Error);
    }

    [Fact]
    public async Task SiElEnvioLanzaUnaExcepcion_NoSePropaga_Y_QuedaComoFallido()
    {
        _correo.Lanzar = new InvalidOperationException("se cayó el servidor");

        var dto = await Crear();

        Assert.Equal(EstadoReserva.Pendiente, dto.Estado);
        Assert.Equal(2, _registro.Datos.Count);
        Assert.True(_registro.Datos.All(n => n.Estado == EstadoEnvio.Fallido && n.Error == "se cayó el servidor"));
    }

    [Fact]
    public async Task SinSmtpConfigurado_TodoFunciona_Y_ElRegistroLoDice()
    {
        _correo.Resultado = ResultadoEnvio.NoConfigurado();

        var dto = await Crear();
        await Gestion().AprobarAsync(new Actor(10, false), dto.Id);

        Assert.True(_registro.Datos.All(n => n.Estado == EstadoEnvio.NoConfigurado));
        Assert.Equal(3, _registro.Datos.Count); // solicitud + aviso al propietario + aprobada
    }

    // ---------------- Contenido seguro ----------------

    [Fact]
    public async Task ElTextoDelUsuario_SeCodificaEnElCorreo()
    {
        await Crear();

        Assert.True(_correo.Enviados.All(c => !c.Cuerpo.Contains("<b>Ruiz</b>")));
        Assert.Contains(_correo.Enviados, c => c.Cuerpo.Contains("&lt;b&gt;Ruiz&lt;/b&gt;"));
    }

    // ---------------- Recordatorios ----------------

    /// <summary>Reserva Aprobada de Ana; "aprobada hace X horas" se fija a mano porque el reloj de la prueba es 2030.</summary>
    private Reserva Aprobada(DateOnly fecha, TimeSpan hora, double aprobadaHaceHoras = 6)
    {
        var r = new Reserva(1, 2, 20, fecha, hora, 2, null).ConId(_reservas.Datos.Count + 1);
        r.Aprobar(10);
        Entidades.Establecer(r, nameof(Reserva.FechaRespuestaUtc), Ahora.AddHours(-aprobadaHaceHoras));
        _reservas.Datos.Add(r);
        return r;
    }

    [Fact]
    public async Task Recordatorio_SeEnviaUnaSolaVez_AlClienteDeUnaReservaProxima()
    {
        var r = Aprobada(Hoy, new TimeSpan(20, 0, 0)); // empieza en 5 h

        Assert.Equal(1, await Notif().EnviarRecordatoriosAsync(horasAntes: 24));
        var correo = Assert.Single(_correo.Enviados);
        Assert.Equal("ana@correo.com", correo.Para);
        Assert.Contains("recordatorio", correo.Asunto);
        Assert.NotNull(r.RecordatorioEnviadoUtc);
        Assert.Contains(_registro.Datos, n => n.Tipo == TipoNotificacion.Recordatorio && n.ReservaId == r.Id);

        // segunda corrida: ya no se repite
        Assert.Equal(0, await Notif().EnviarRecordatoriosAsync(24));
        Assert.Single(_correo.Enviados);
    }

    [Fact]
    public async Task Recordatorio_NoSeEnviaFueraDeLaVentana_NiAReservasPasadas_NiPendientes()
    {
        Aprobada(Manana, new TimeSpan(20, 0, 0));                        // dentro de 29 h: aún no
        Aprobada(Hoy, new TimeSpan(14, 0, 0));                           // ya empezó
        var pendiente = new Reserva(1, 1, 20, Hoy, new TimeSpan(21, 0, 0), 2, null).ConId(99);
        _reservas.Datos.Add(pendiente);                                  // sin aprobar
        var cancelada = Aprobada(Hoy, new TimeSpan(21, 30, 0));
        cancelada.Cancelar();

        Assert.Equal(0, await Notif().EnviarRecordatoriosAsync(24));
        Assert.Empty(_correo.Enviados);
    }

    [Fact]
    public async Task Recordatorio_NoSeEnviaSiLaReservaSeApruebaJustoAntes()
    {
        Aprobada(Hoy, new TimeSpan(18, 0, 0), aprobadaHaceHoras: 0.5);   // acaba de recibir la confirmación

        Assert.Equal(0, await Notif().EnviarRecordatoriosAsync(24));
        Assert.Empty(_correo.Enviados);
    }

    [Fact]
    public async Task Recordatorio_ElMinimoTrasLaAprobacion_EsConfigurable()
    {
        Aprobada(Hoy, new TimeSpan(18, 0, 0), aprobadaHaceHoras: 0.5);

        Assert.Equal(1, await Notif().EnviarRecordatoriosAsync(horasAntes: 24, minutosTrasAprobacion: 0));
    }

    [Fact]
    public async Task Recordatorio_ConVentanaMasCorta_SoloIncluyeLasMasCercanas()
    {
        Aprobada(Hoy, new TimeSpan(16, 30, 0));  // en 1,5 h
        Aprobada(Hoy, new TimeSpan(21, 0, 0));   // en 6 h

        Assert.Equal(1, await Notif().EnviarRecordatoriosAsync(horasAntes: 3));
        Assert.Single(_correo.Enviados);
    }

    [Fact]
    public async Task Recordatorio_SiElCorreoFalla_NoSeReintentaEnCadaCiclo()
    {
        _correo.Resultado = ResultadoEnvio.Fallido("sin conexión");
        Aprobada(Hoy, new TimeSpan(20, 0, 0));

        await Notif().EnviarRecordatoriosAsync(24);
        await Notif().EnviarRecordatoriosAsync(24);

        Assert.Single(_registro.Datos);
        Assert.Equal(EstadoEnvio.Fallido, _registro.Datos[0].Estado);
    }
}
