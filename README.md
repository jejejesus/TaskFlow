# TaskFlow

TaskFlow es una plataforma en desarrollo para gestionar tareas y proyectos, de forma individual o en equipo. Su meta es ofrecer una alternativa a la suite Projects de ClickUp: tareas, dashboards, tablero, Gantt, vistas, metas y sprints en un solo lugar.

El repositorio contiene una API REST en ASP.NET Core con PostgreSQL y una aplicación web en Next.js.

## Estado actual

La API va por delante de la web. Esta tabla resume qué se puede usar hoy:

| Funcionalidad | API | Web |
| --- | --- | --- |
| Registro, inicio y cierre de sesión | Disponible | Disponible |
| Tareas: crear, editar, eliminar, cambiar estatus | Disponible | Disponible, con lista, kanban, página de detalle, creación desde cualquier página, subtareas, listas de verificación, tareas relacionadas, campos personalizados, duplicado y papelera |
| Búsqueda, filtros, orden y paginación de tareas | Disponible | Disponible en la vista de lista |
| Resumen de inicio | Se arma con las consultas existentes | Disponible |
| Proyectos | Disponible | Disponible, con archivado y cierre, y una clave para identificar sus tareas, como `WEB-42`; el equipo solo se elige al crearlos |
| Perfil y contraseña | Disponible | Disponible; la foto se sube desde el equipo |
| Equipos, roles e invitaciones | Disponible | Disponible; las acciones se adaptan al rol |
| Notificaciones | Disponible | Disponible, con preferencias de correo |
| Actividad | Disponible | Disponible, con filtros por equipo, proyecto y tipo |
| Auditoría del equipo | Disponible | Disponible para administradores |
| Comentarios en las tareas | Disponible | Disponible, con Markdown, imágenes, menciones y reacciones |
| Archivos adjuntos | Disponible | Disponible, con progreso y vista previa de imágenes |
| Tiempo real | Disponible, con una sola copia de la API | Disponible; las páginas muestran los cambios de las demás personas sin recargarlas |
| Menciones | Disponible | Disponible; sugiere integrantes al escribir `@` en una tarea o un comentario |
| Gantt, metas, sprints y dashboards configurables | Pendiente | Pendiente |

El plan completo está en [TODO.md](TODO.md).

## Estructura

```text
TaskFlow/
├── Apps/
│   └── Web/                       # Aplicación web (Next.js)
├── Services/
│   ├── Services.Api/              # Controladores y configuración HTTP
│   ├── Services.Application/      # Casos de uso, DTOs e interfaces
│   ├── Services.Domain/           # Entidades y reglas de negocio
│   ├── Services.Infrastructure/   # PostgreSQL, JWT, correo y migraciones
│   ├── tests/Services.UnitTests/  # Pruebas unitarias (xUnit)
│   └── Services.slnx
├── LICENSE.md
├── README.md
└── TODO.md
```

Cada parte tiene su propia guía: [API](Services/README.md) y [aplicación web](Apps/Web/README.md).

## Requisitos

- SDK de .NET 10 y la herramienta `dotnet-ef` 10.x.
- PostgreSQL, con un usuario que pueda crear y modificar la base de datos.
- Node.js 20.9 o posterior.
- pnpm; la versión del proyecto está fijada en `Apps/Web/package.json`.

## Inicio rápido

### 1. Configura la API

Genera una clave para firmar los JWT. Debe tener al menos 32 bytes en Base64:

```bash
# Linux, macOS o Git Bash
openssl rand -base64 32
```

```powershell
# PowerShell 7
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

Desde `Services/Services.Api/`, guarda la configuración en User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TaskFlow;Username=postgres;Password=TU_PASSWORD"
dotnet user-secrets set "Jwt:Issuer" "TaskFlow.Api"
dotnet user-secrets set "Jwt:Audience" "TaskFlow.Client"
dotnet user-secrets set "Jwt:SecretKey" "TU_CLAVE_BASE64"
```

### 2. Crea la base de datos y ejecuta la API

Desde `Services/`:

```bash
dotnet restore Services.slnx
dotnet ef database update --project Services.Infrastructure --startup-project Services.Api -- --environment Development
dotnet run --project Services.Api --launch-profile https
```

La API queda en `https://localhost:7120` y su documentación interactiva en `https://localhost:7120/scalar/v1`.

### 3. Ejecuta la web

Desde `Apps/Web/`, en otra terminal:

```bash
pnpm install
pnpm dev
```

Abre `http://localhost:3000` y crea una cuenta. Si la API usa otra dirección, define `API_BASE_URL` como se explica en la [guía de la web](Apps/Web/README.md#configuración).

## Comprobaciones

| Carpeta | Comando | Qué revisa |
| --- | --- | --- |
| `Services/` | `dotnet build Services.slnx` | Compilación de la API |
| `Services/` | `dotnet test tests/Services.UnitTests` | Pruebas unitarias |
| `Apps/Web/` | `pnpm build` | Compilación y tipos de la web |
| `Apps/Web/` | `pnpm exec oxlint` | Reglas de código |

La web todavía no tiene pruebas automatizadas.

## Licencia

TaskFlow se puede usar **solo con fines personales y no comerciales**. No se permite usarlo en empresas u organizaciones, venderlo, ofrecerlo como servicio ni redistribuirlo sin autorización escrita. Consulta los términos completos en [LICENSE.md](LICENSE.md).

Como restringe el uso, no es una licencia de código abierto.

## Autoría

Desarrollado por el Ing. Jesús Manuel Bañuelos Ibarra ([@jejejesus](https://github.com/jejejesus)).
