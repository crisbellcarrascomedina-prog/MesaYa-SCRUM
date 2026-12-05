# 🍽️ MesaYa — Sistema de Reservas para Restaurantes

Aplicación web de reservas de mesas para restaurantes. **ASP.NET Core 8 MVC + API REST + SQL Server** con **Arquitectura Limpia**.

- **Clientes:** buscan restaurantes, ven menú y horario, reservan una mesa y siguen o cancelan sus reservas.
- **Propietarios:** administran el perfil, el menú, el horario y las mesas de sus restaurantes; aprueban o rechazan reservas (el cliente recibe un correo) y ven la ocupación del día **en tiempo real** (SignalR).
- **Administrador del sistema:** usuarios, roles y permisos, y bitácora de auditoría.

## Requisitos
.NET SDK 8.0+ · Visual Studio 2022 (o la CLI `dotnet`) · SQL Server / LocalDB

## Cómo ejecutar
```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Reservas.Web        # https://localhost:7080
dotnet run --project src/Reservas.Api        # https://localhost:7090/swagger
```
En Visual Studio: abrir `SistemaReservas.sln`, establecer **Reservas.Web** como proyecto de inicio y pulsar F5.

La cadena de conexión está en `src/Reservas.Web/appsettings.json` (por defecto **LocalDB**, base `ReservasDb`). Para SQL Server Express:
`Server=.\SQLEXPRESS;Database=ReservasDb;Trusted_Connection=True;TrustServerCertificate=True`.
Al arrancar se crea la base de datos, el catálogo de permisos y las cuentas iniciales. **La Web y la API deben apuntar a la misma base.**

### Cuentas iniciales
El administrador se crea siempre que no haya usuarios; las demás cuentas y los 6 restaurantes de ejemplo (*El Fogón Criollo, La Trattoria Bella Vista, Mar y Sol Marisquería, Sakura Sushi Bar, Parrilla Don Aurelio, Café del Parque*), solo en **Desarrollo**.

| Correo | Contraseña | Rol |
|---|---|---|
| `admin@reservas.com` | `Admin123!` | Administrador |
| `propietario@reservas.com` | `Propietario123!` | Propietario (dueño de los 6 restaurantes de ejemplo) |
| `cliente@reservas.com` | `Cliente123!` | Cliente |

En producción cambie las claves con `Seed:AdminPassword` (user-secrets o variable de entorno).
**¿No puede entrar?** (clave olvidada, cuenta bloqueada): en `appsettings.Development.json` ponga `"Seed": { "RestablecerPasswords": true }`, ejecute una vez y vuelva a `false`. Solo actúa en Desarrollo.

### Notificaciones por correo (HU-22)
MesaYa avisa por correo al cliente y al propietario en cada paso de la reserva y deja un registro (*Correos enviados* en el menú). Detalle completo en [`docs/HU-22-Notificaciones-por-correo.md`](docs/HU-22-Notificaciones-por-correo.md).

Complete la sección `Correo` de `appsettings.json` (SMTP; con Gmail use una *contraseña de aplicación*):
```json
"Correo": { "Host": "smtp.gmail.com", "Puerto": 587, "Remitente": "tu@correo.com", "Clave": "••••", "NombreRemitente": "MesaYa" },
"Notificaciones": { "Habilitado": true, "HorasRecordatorio": 24, "MinutosTrasAprobacion": 120, "IntervaloMinutos": 15 }
```
Sin configurar el SMTP, nada se rompe: los correos **no salen**, quedan registrados como *Sin SMTP* y se avisa en la pantalla *Correos enviados*. Guarde la clave en *user-secrets*, no en el repositorio.

> **Si ya tenía una base de datos creada con una versión anterior**, al arrancar se agrega sola la tabla `Notificaciones` y la columna `Reservas.RecordatorioEnviadoUtc` (sin perder datos). Si usa migraciones de EF Core, genere una nueva: `Add-Migration HU22_Notificaciones`.

### Migraciones (recomendado para entregar)
Sin migraciones el esquema se crea con `EnsureCreated`. Para usarlas, elimine la base y, en la *Consola del Administrador de paquetes* (proyecto predeterminado `Reservas.Infrastructure`):
```
Add-Migration Inicial -StartupProject Reservas.Web
Update-Database -StartupProject Reservas.Web
```

## Estructura
```
src/Reservas.Domain          entidades y reglas: Reserva (máquina de estados), Restaurante (horario, asignación de mesa), Mesa, Usuario
src/Reservas.Application     casos de uso y contratos: reservas, restaurantes, panel, seguridad, listados paginados
src/Reservas.Infrastructure  EF Core + SQL Server, repositorios, transacción serializable, auditoría, correo SMTP
src/Reservas.Web             MVC (Razor) + SignalR para el panel en tiempo real
src/Reservas.Api             API REST con JWT y Swagger (docs/API.md)
tests/Reservas.Tests         xUnit: dominio, casos de uso, seguridad y pruebas de arquitectura
docs/                        ANALISIS.md, ARQUITECTURA.md, API.md
```

## Seguridad en pocas líneas
- Cada acción exige un permiso `Modulo.Accion` (`[Authorize(Policy = Permisos.ReservasGestionar)]`). El **Administrador** siempre los tiene todos; Propietario y Cliente reciben los que el administrador marque en *Roles y permisos*.
- Un propietario solo ve y gestiona **sus** restaurantes y las reservas de estos; si intenta tocar los de otro recibe «no encontrado».
- El registro público solo crea **Clientes o Propietarios**; nadie puede registrarse como administrador.
- Contraseñas con PBKDF2; 5 intentos fallidos bloquean la cuenta 15 minutos; todo cambio queda en la *Bitácora*.

## Reservas sin dobles asignaciones
La disponibilidad se lee y la reserva se guarda dentro de una **transacción Serializable** con reintento, y un **índice único filtrado** en SQL Server (`UX_Reservas_Mesa_Fecha_Hora_Activa`) actúa como última defensa. Si dos clientes piden la misma mesa a la vez, uno la obtiene y al otro se le asigna otra mesa libre o se le informa que no hay disponibilidad (HTTP 409 en la API). Ver `docs/ARQUITECTURA.md`.
