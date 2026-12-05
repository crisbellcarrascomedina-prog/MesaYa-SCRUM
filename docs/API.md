# API REST

`dotnet run --project src/Reservas.Api` → Swagger en `https://localhost:7090/swagger`.
Autenticación **JWT Bearer**: obtenga el token en `POST /api/auth/login` y envíelo en `Authorization: Bearer <token>`.
Errores en formato `application/problem+json`: **400** regla de negocio o validación, **401** sin token o credenciales incorrectas, **403** sin permiso, **404** no encontrado (también cuando el recurso es de otro propietario), **409** sin mesas disponibles / mesa tomada al mismo tiempo, **423** cuenta bloqueada.
Fechas `yyyy-MM-dd`, horas `HH:mm`. Listados paginados: `?pagina=1&tamano=10`.

## Autenticación
| Método y ruta | Permiso | Descripción |
|---|---|---|
| `POST /api/auth/login` | público | `{ "email", "password" }` → token, usuario y permisos |
| `POST /api/auth/registro` | público | Crea Cliente (o Propietario con `esPropietario: true`) y devuelve el token. Nunca crea administradores |
| `GET /api/auth/me` | sesión | Usuario y permisos efectivos |
| `POST /api/auth/logout` | sesión | Solo deja el registro; el cliente descarta el token |

## Restaurantes y mesas
| Método y ruta | Permiso | Descripción |
|---|---|---|
| `GET /api/restaurantes?texto=` | público | Catálogo paginado |
| `GET /api/restaurantes/{id}` | público | Perfil, menú, horario y mesas |
| `GET /api/restaurantes/mios` | `Restaurantes.Editar` | Restaurantes que administra |
| `POST /api/restaurantes` | `Restaurantes.Crear` | Crea (queda a nombre del solicitante) |
| `PUT /api/restaurantes/{id}` | `Restaurantes.Editar` | Edita perfil, horario y menú |
| `GET /api/restaurantes/{id}/mesas` | `Mesas.Ver` | Mesas |
| `POST /api/restaurantes/{id}/mesas` | `Mesas.Editar` | `{ "numero", "capacidad" }` |
| `PATCH /api/restaurantes/{id}/mesas/{mesaId}/estado` | `Mesas.Editar` | `{ "activo": true/false }` |
| `DELETE /api/restaurantes/{id}/mesas/{mesaId}` | `Mesas.Editar` | No si tiene reservas activas |

## Reservas del cliente
| Método y ruta | Permiso | Descripción |
|---|---|---|
| `POST /api/reservas` | `Reservas.Crear` | `{ "restauranteId", "fecha", "hora", "numeroPersonas", "comentarios" }` → 201 Pendiente con la mesa asignada |
| `GET /api/reservas/mias` | `Reservas.VerPropias` | Sus reservas |
| `POST /api/reservas/{id}/cancelar` | `Reservas.VerPropias` | Solo las propias, pendientes o aprobadas |

## Panel del propietario
| Método y ruta | Permiso | Descripción |
|---|---|---|
| `GET /api/panel` | `Panel.Ver` | Reservas de hoy, pendientes, mesas ocupadas y % de ocupación |
| `GET /api/panel/reservas?estado=&fecha=&texto=` | `Reservas.Gestionar` | Reservas de sus restaurantes |
| `POST /api/panel/reservas/{id}/aprobar` | `Reservas.Gestionar` | Pendiente → Aprobada (+ correo) |
| `POST /api/panel/reservas/{id}/rechazar` | `Reservas.Gestionar` | `{ "motivo" }` Pendiente → Rechazada (+ correo) |
| `POST /api/panel/reservas/{id}/en-mesa` | `Reservas.Gestionar` | Aprobada → En mesa |
| `POST /api/panel/reservas/{id}/completar` | `Reservas.Gestionar` | En mesa → Completada |
| `POST /api/panel/reservas/{id}/no-show` | `Reservas.Gestionar` | Aprobada → No-show |

## Notificaciones por correo (HU-22)
| Método y ruta | Permiso | Descripción |
|---|---|---|
| `GET /api/notificaciones?estado=&texto=` | `Notificaciones.Ver` | Registro de correos (tipo, destinatario, asunto, estado, error, reserva). El administrador ve todos; el propietario, los de sus restaurantes. `estado`: `Enviado`, `Fallido`, `NoConfigurado` |

Los correos se disparan solos al crear, aprobar, rechazar y cancelar reservas (también desde esta API). Los **recordatorios** los envía la aplicación Web.

## Seguridad
`GET/POST/PUT/PATCH /api/usuarios…` (`Usuarios.*`), `GET/PUT /api/roles…` (`Roles.*`) y `GET /api/auditoria` (`Auditoria.Ver`, por defecto últimos 7 días).
