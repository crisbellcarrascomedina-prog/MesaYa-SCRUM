# Arquitectura Limpia

```
Web (MVC + SignalR) ──┐
Api (REST + JWT)    ──┼──► Application ──► Domain
                      └──► Infrastructure ──► Application   (implementa los contratos de Application)
```

| Proyecto | Depende de | Contiene |
|---|---|---|
| `Reservas.Domain` | — | Entidades y reglas: `Reserva` (máquina de estados), `Restaurante` (horario y asignación de mesa), `Mesa`, `Usuario` |
| `Reservas.Application` | Domain | Casos de uso (`ReservaService`, `GestionReservasService`, `RestauranteService`, `AuthService`…), DTOs y contratos (`IReservaRepositorio`, `IEmailSender`, `INotificadorReservas`…) |
| `Reservas.Infrastructure` | Application | EF Core + SQL Server, repositorios, `EjecutorTransaccional`, auditoría, SMTP |
| `Reservas.Web` | Application, Infrastructure | MVC, autenticación por cookie, hub de SignalR |
| `Reservas.Api` | Application, Infrastructure | API REST, JWT, Swagger |
| `Reservas.Tests` | Domain, Application, Infrastructure | xUnit; `ArquitecturaTests` verifica las referencias entre capas |

## Modelo del dominio
- **Restaurante** (propietario, horario, duración de reserva, menú) → **Mesa** (número, capacidad, activa).
- **Reserva**: restaurante, mesa asignada, cliente, fecha, hora, personas, estado y quién respondió.
- `Restaurante.BuscarMesaDisponible` elige la mesa **activa más pequeña** que alcance y que no se solape con otra reserva activa del día (rango `[hora, hora + duración)`).

### Estados de la reserva
```
Pendiente ──aprobar──► Aprobada ──llegó──► EnMesa ──► Completada
    │  └──rechazar──► Rechazada     │
    └────────cancelar (cliente) ────┴──► Cancelada        Aprobada ──no llegó──► NoShow
```
Ocupan mesa: Pendiente, Aprobada y EnMesa. Las transiciones inválidas lanzan `DomainException`.

## Concurrencia: dos clientes, una mesa
1. `ReservaService.CrearAsync` valida fecha y horario y llama a `IEjecutorTransaccional.EjecutarSerializableAsync`.
2. Dentro de la transacción **Serializable** lee las reservas activas del día, elige mesa y guarda.
3. Si hay deadlock, la estrategia de reintentos de EF repite todo; si el **índice único filtrado**
   `(MesaId, Fecha, Hora) WHERE Estado IN (Pendiente, Aprobada, EnMesa)` rechaza un duplicado, se repite hasta 3 veces
   (volviendo a leer la disponibilidad) y, si no hay salida, se lanza `ConflictoException` → HTTP 409 / mensaje en pantalla.

## Seguridad: permisos y auditoría
- `Application/Seguridad/Permisos` define el catálogo `Modulo.Accion` y lo que recibe cada rol la primera vez; después manda lo que el administrador configure en *Roles y permisos*.
- `PermisoPolicyProvider` crea una política por permiso y `PermisoAuthorizationHandler` la evalúa (el Administrador siempre pasa; caché de 5 min).
- `AuditoriaInterceptor` (interceptor de EF Core) escribe `AuditLogs` en el mismo `SaveChanges` con el usuario de `IUsuarioActual`, que Web y Api implementan con su `HttpContext`; así `Infrastructure` no depende de ASP.NET.
- Propiedad: `RestauranteService` y `GestionReservasService` comparan `Restaurante.PropietarioId` con el actor y responden «no encontrado» si no coincide.

## Tiempo real
`INotificadorReservas` (Application) se implementa en Web con SignalR (`HubNotificador`). Cada reserva nueva o cambio de estado avisa al grupo `gestion`; el navegador del panel pide entonces `/Panel/Contenido`. Los eventos solo llevan ids y estado. El panel también se refresca cada 30 s por si la conexión en vivo falla.
**Limitación:** la API es otro proceso; sus cambios no disparan el aviso en vivo de la Web (el refresco de 30 s sí los muestra).

## Notificaciones por correo (HU-22)
- `NotificacionesService` (Application) decide **a quién** se avisa en cada evento, arma el correo con `PlantillasCorreo` y lo envía por `IEmailSender`; después guarda un `NotificacionCorreo` con el resultado (`Enviado`, `Fallido` o `NoConfigurado`). **Nunca lanza**: un fallo de correo no deshace la reserva.
- `SmtpEmailSender` (Infrastructure) implementa `IEmailSender` y devuelve un `ResultadoEnvio` en lugar de excepciones.
- `RecordatoriosHostedService` (Web) llama a `EnviarRecordatoriosAsync` cada `IntervaloMinutos`. Corre solo en la Web para no duplicar envíos; cada reserva se recuerda una vez (`Reserva.RecordatorioEnviadoUtc`).
- Consulta: página *Correos enviados* (Web) y `GET /api/notificaciones`, protegidas por `Notificaciones.Ver`; el propietario ve solo los correos de reservas de sus restaurantes.

## Decisiones de eficiencia
Versiones de paquetes centralizadas (`Directory.Packages.props`), `AddDbContextPool` + `EnableRetryOnFailure`, lecturas con `AsNoTracking`, listados paginados en SQL, compresión de respuestas, CI en GitHub Actions.
