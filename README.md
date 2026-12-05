# 🍽️ MesaYa — Sistema de Reservas para Restaurantes

Aplicación web de reservas de mesas para restaurantes. **ASP.NET Core 8 MVC + API REST + SQL Server**, con Arquitectura Limpia.

## Documentación Scrum

Este repositorio también contiene la documentación de gestión ágil del proyecto MesaYa, incluyendo:

- Product Backlog.
- Sprint Backlogs.
- Historias de usuario.
- Organización y seguimiento de los Sprints.

La documentación se encuentra en la carpeta `01-Informacion-General`.

## Descripción del sistema

- **Clientes:** buscan restaurantes, consultan menús y horarios, reservan mesas y gestionan sus reservas.
- **Propietarios:** administran restaurantes, menús, horarios y mesas; aprueban o rechazan reservas.
- **Administrador:** gestiona usuarios, roles, permisos y auditoría.

## Tecnologías

- ASP.NET Core 8 MVC
- API REST
- C#
- SQL Server
- Entity Framework Core
- SignalR
- Arquitectura Limpia

## Requisitos

.NET SDK 8.0+, Visual Studio 2022 o superior y SQL Server / LocalDB.

## Cómo ejecutar

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Reservas.Web
```

## Estructura del proyecto

```text
SistemaReservas/
├── 01-Informacion-General/
│   ├── 02-Product-Backlog/
│   └── 03-Sprint-Backlogs/
├── docs/
├── src/
│   ├── Reservas.Api/
│   ├── Reservas.Application/
│   ├── Reservas.Domain/
│   ├── Reservas.Infrastructure/
│   └── Reservas.Web/
├── tests/
├── README.md
└── SistemaReservas.sln
```

## Objetivo

Desarrollar un sistema web que facilite la gestión de reservas de restaurantes, aplicando metodologías ágiles Scrum y buenas prácticas de desarrollo de software.