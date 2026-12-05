# HU-22 · Notificaciones por correo

**Como** cliente o propietario de un restaurante,
**quiero** recibir un correo cuando algo importante ocurre con una reserva,
**para** estar informado sin tener que entrar al sistema.

**Prioridad:** Alta · **Estado:** Completa

## Correos que envía el sistema

| # | Evento | Destinatario | Asunto | Tipo registrado |
|---|---|---|---|---|
| 1 | El cliente solicita una reserva | Cliente | *MesaYa: recibimos tu solicitud de reserva* | `SolicitudRecibida` |
| 2 | El cliente solicita una reserva | Propietario del restaurante | *MesaYa: nueva reserva por responder en …* | `NuevaReservaPropietario` |
| 3 | El propietario aprueba | Cliente | *MesaYa: tu reserva fue aprobada* | `ReservaAprobada` |
| 4 | El propietario rechaza (con motivo) | Cliente | *MesaYa: tu reserva no pudo confirmarse* | `ReservaRechazada` |
| 5 | El cliente cancela | Cliente | *MesaYa: reserva cancelada* | `ReservaCancelada` |
| 6 | El cliente cancela | Propietario | *MesaYa: un cliente canceló su reserva en …* | `CancelacionPropietario` |
| 7 | Falta poco para la reserva aprobada | Cliente | *MesaYa: recordatorio de tu reserva* | `Recordatorio` |

El contenido incluye restaurante, dirección, teléfono, fecha, hora, personas, mesa asignada y comentarios. El correo al propietario añade el nombre, correo y teléfono del cliente.

## Criterios de aceptación

**CA-1 · Solicitud recibida.** *Dado* un cliente con sesión iniciada, *cuando* solicita una reserva, *entonces* recibe un correo que dice que la solicitud está pendiente y el propietario recibe un aviso con los datos del cliente.

**CA-2 · Aprobación.** *Cuando* el propietario aprueba una reserva pendiente, *entonces* el cliente recibe un correo de confirmación con dirección, teléfono, fecha, hora y mesa.

**CA-3 · Rechazo.** *Cuando* el propietario rechaza una reserva, *entonces* el cliente recibe un correo con el motivo (si se escribió).

**CA-4 · Cancelación.** *Cuando* el cliente cancela, *entonces* recibe una confirmación y el propietario recibe un aviso de que la mesa quedó libre.

**CA-5 · Recordatorio.** *Dado* una reserva **Aprobada** que empieza dentro de `HorasRecordatorio` (24 h por defecto), *entonces* el cliente recibe **un solo** recordatorio. No se envía a reservas pendientes, rechazadas, canceladas ni ya iniciadas, ni a las aprobadas hace menos de `MinutosTrasAprobacion` (120 por defecto, para no duplicar la confirmación).

**CA-6 · El correo no bloquea la reserva.** *Dado* que el servidor SMTP falla o no está configurado, *entonces* la reserva se crea, aprueba o cancela con normalidad y el problema queda registrado.

**CA-7 · Registro.** Cada intento de envío queda guardado con fecha, tipo, destinatario, asunto, reserva, estado (`Enviado`, `Fallido`, `NoConfigurado`) y el error si lo hubo.

**CA-8 · Consulta.** La pantalla **Correos enviados** (y `GET /api/notificaciones`) lista el registro con filtros por estado y destinatario/asunto, paginado. Exige el permiso `Notificaciones.Ver`: el administrador ve todo; el propietario, solo los correos de reservas de sus restaurantes; el cliente no tiene acceso.

**CA-9 · Seguridad del contenido.** Todo texto escrito por usuarios (nombre, comentarios, motivo) se codifica en el HTML del correo.

**CA-10 · Configurable.** El SMTP, la ventana del recordatorio, el intervalo de revisión y la posibilidad de desactivar los recordatorios se ajustan en `appsettings.json` sin recompilar.

## Configuración
```json
"Correo": { "Host": "smtp.gmail.com", "Puerto": 587, "Remitente": "tu@correo.com", "Clave": "contraseña-de-aplicación", "NombreRemitente": "MesaYa" },
"Notificaciones": { "Habilitado": true, "HorasRecordatorio": 24, "MinutosTrasAprobacion": 120, "IntervaloMinutos": 15 }
```
Con Gmail: activar la verificación en dos pasos y crear una *contraseña de aplicación*. Guardar la clave con `dotnet user-secrets set "Correo:Clave" "…"` en `src/Reservas.Web`.

## Implementación
| Capa | Pieza |
|---|---|
| Domain | `NotificacionCorreo`, `TipoNotificacion`, `EstadoEnvio`; `Reserva.RecordatorioEnviadoUtc` |
| Application | `NotificacionesService`, `PlantillasCorreo`, `IEmailSender` (devuelve `ResultadoEnvio`), `INotificacionRepositorio`, permiso `Notificaciones.Ver` |
| Infrastructure | `SmtpEmailSender`, `NotificacionRepositorio`, configuración de EF, `ActualizacionEsquema` (agrega la tabla y la columna a bases existentes) |
| Web | `RecordatoriosHostedService`, `NotificacionesController` y vista *Correos enviados* |
| Api | `GET /api/notificaciones` |
| Tests | `NotificacionesCorreoTests` (16 casos) |

## Cómo probarla (demostración)
1. Sin SMTP: inicie sesión como `cliente@reservas.com`, reserve una mesa y entre como `admin@reservas.com` a **Correos enviados**: aparecen 2 correos con estado **Sin SMTP**.
2. Con SMTP configurado, repita: los correos llegan a las bandejas (use correos reales en los usuarios de prueba).
3. Como `propietario@reservas.com`, apruebe la reserva desde el **Panel**; el cliente recibe la confirmación. Rechace otra con un motivo.
4. Como cliente, cancele una reserva: llegan los dos avisos.
5. Recordatorio (prueba rápida): ponga `"MinutosTrasAprobacion": 0`, `"IntervaloMinutos": 1`, reserve para dentro de unas horas, apruebe y espere ~1 minuto: llega un único recordatorio y aparece en el registro.

## Fuera de alcance
Plantillas editables desde la interfaz, reintentos automáticos de correos fallidos, SMS/WhatsApp y preferencias de notificación por usuario.
