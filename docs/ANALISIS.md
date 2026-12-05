# Análisis de la migración

El proyecto original (`SistemaReservasRestaurante`: un solo proyecto ASP.NET Core con controladores API, frontend React en `wwwroot` y SQLite) se reconstruyó con la estructura de `sistema-gestion-pescaderia`.

## Qué se conservó (mismas funciones)
Registro e inicio de sesión · perfil del restaurante (horario, menú, mesas) · reserva con asignación de mesa y validación de disponibilidad · aprobar/rechazar con correo al cliente · estados *en mesa*, *completada* y *no-show* · panel con ocupación del día en tiempo real (SignalR) · cancelación por el cliente.

## Equivalencias
| Antes | Ahora |
|---|---|
| `Models/*`, `Dtos/*` | `Domain/Entities` (con reglas) + `Application/*/…Dtos` |
| `Controllers/*` (lógica dentro) | Casos de uso en `Application`; controladores finos en `Web` y `Api` |
| `ApplicationDbContext` | `Infrastructure/Persistence/AppDbContext` + una `IEntityTypeConfiguration` por entidad |
| `ReservasHub` | `Web/Realtime` (`INotificadorReservas` en Application) |
| `EmailSender` | `IEmailSender` (Application) + `SmtpEmailSender` (Infrastructure) |
| React + SQLite | Razor + **SQL Server**; la API REST sigue disponible con JWT |
| `DbInitializer` | `Infrastructure/Persistence/DbInitializer` (+ permisos y cuentas de ejemplo) |

## Cambios de comportamiento (intencionales)
1. **Registro:** antes cualquiera podía marcarse como administrador al registrarse. Ahora hay un rol **Propietario** (administra sus restaurantes) y el rol **Administrador** solo lo asigna otro administrador.
2. **Estados:** solo se aprueba/rechaza una reserva *Pendiente*, y las transiciones siguen un orden fijo (antes se podía aprobar una cancelada).
3. **Propiedad:** un propietario ya no puede gestionar restaurantes ni reservas ajenos.
4. **Concurrencia:** transacción Serializable con reintento y mensaje de conflicto, además del índice único filtrado.
5. **Hora del día:** no se puede reservar hoy en una hora que ya pasó.
6. **Mesas:** no se elimina una mesa con reservas activas; no hay dos mesas con el mismo número en un restaurante.
7. **Correo:** el texto del cliente se codifica antes de ir en el HTML del correo; sin SMTP configurado solo se registra en el log.
8. **Listados** paginados con búsqueda; **bitácora de auditoría**, **bloqueo de cuenta** y **permisos por rol** (heredados del ejemplo).
