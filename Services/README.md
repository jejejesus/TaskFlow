# TaskFlow Services

API REST de TaskFlow, hecha con ASP.NET Core 10, Entity Framework Core y PostgreSQL. Gestiona cuentas, tareas, proyectos, equipos, comentarios, menciones, notificaciones, actividad y auditoría.

## Estructura

| Proyecto | Responsabilidad |
| --- | --- |
| `Services.Api` | Controladores, configuración HTTP y documentación OpenAPI |
| `Services.Application` | Casos de uso, permisos, DTOs e interfaces |
| `Services.Domain` | Entidades, enumeraciones y objetos de valor |
| `Services.Infrastructure` | PostgreSQL, migraciones, JWT, contraseñas, correo SMTP y trabajo en segundo plano |
| `tests/Services.UnitTests` | Pruebas unitarias con xUnit |

Las reglas de negocio y los permisos viven en `Domain` y `Application`. Los controladores solo traducen entre HTTP y los servicios.

## Requisitos

- SDK de .NET 10.
- PostgreSQL, con un usuario que pueda crear y modificar la base de datos.
- `dotnet-ef` 10.x:

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
```

## Configuración

Para desarrollo, usa User Secrets desde `Services.Api/`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TaskFlow;Username=postgres;Password=TU_PASSWORD"
dotnet user-secrets set "Jwt:Issuer" "TaskFlow.Api"
dotnet user-secrets set "Jwt:Audience" "TaskFlow.Client"
dotnet user-secrets set "Jwt:SecretKey" "TU_CLAVE_BASE64"
```

| Clave | Obligatoria | Descripción |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Sí | Cadena de conexión de PostgreSQL |
| `Jwt:Issuer` | Sí | Emisor del token |
| `Jwt:Audience` | Sí | Audiencia del token |
| `Jwt:SecretKey` | Sí | Al menos 32 bytes aleatorios en Base64 |
| `Jwt:ExpirationMinutes` | No | Vigencia del token; 10080 minutos (7 días) si no se indica |
| `Email:Enabled` | No | Activa el envío de correos; desactivado de forma predeterminada |
| `Email:Host`, `Email:Port`, `Email:UseSsl` | Con correo activo | Servidor SMTP; puerto 587 con SSL de forma predeterminada |
| `Email:UserName`, `Email:Password` | Según el servidor | Credenciales SMTP |
| `Email:FromAddress`, `Email:FromName` | No | Remitente de los correos |
| `BackgroundJobs:{nombre}:Enabled` | No | Activa un [trabajo en segundo plano](#trabajo-en-segundo-plano); `true` si no se indica |
| `BackgroundJobs:{nombre}:Interval` | No | Cada cuánto se ejecuta, entre 1 minuto y 30 días: `06:00:00` son seis horas y `1.00:00:00`, un día |
| `Storage:Provider` | No | Dónde se guardan los archivos: `Local` (predeterminado) o `S3` |
| `Storage:LocalPath` | No | Carpeta del disco local; `App_Data/storage` dentro de `Services.Api` si no se indica |
| `Storage:S3:ServiceUrl`, `Storage:S3:Region`, `Storage:S3:Bucket` | Con `S3` | Datos del bucket |
| `Storage:S3:AccessKey`, `Storage:S3:SecretKey` | Con `S3` | Credencial del bucket |
| `Storage:S3:ForcePathStyle` | Según el proveedor | `true` para Neon |

Fuera de Development, usa variables de entorno con doble guion bajo, por ejemplo `Jwt__SecretKey`. `appsettings.Example.json` es solo una plantilla y no se carga. No guardes credenciales reales en Git.

## Archivos

Las fotos de perfil, los archivos adjuntos y las imágenes de los comentarios se guardan en el disco local o en un bucket privado compatible con S3. Para usar un bucket de Neon, crea una credencial con `storage:read` y `storage:write`, y configúralo desde `Services.Api/`:

```bash
dotnet user-secrets set "Storage:Provider" "S3"
dotnet user-secrets set "Storage:S3:ServiceUrl" "https://ENDPOINT_DE_LA_RAMA"
dotnet user-secrets set "Storage:S3:Region" "us-east-2"
dotnet user-secrets set "Storage:S3:Bucket" "taskflow-bucket"
dotnet user-secrets set "Storage:S3:ForcePathStyle" "true"
dotnet user-secrets set "Storage:S3:AccessKey" "TOKEN_ID"
dotnet user-secrets set "Storage:S3:SecretKey" "S3_SECRET_ACCESS_KEY"
```

- Si falta algún dato del bucket, la API no inicia. Si el bucket no responde o rechaza la credencial, la causa queda en el registro de la API, los archivos devuelven `503` y lo demás sigue funcionando.
- Cambiar de almacenamiento no mueve los archivos. Para conservarlos, copia las carpetas `profile-photos`, `attachments`, `attachment-previews` y `comment-images` al nuevo lugar con los mismos nombres.
- Cada seis horas, de forma predeterminada, se eliminan los archivos con más de un día que nadie usa. Dos API con la misma base de datos deben usar el mismo almacenamiento y la misma versión: una anterior a la migración `AddTaskAttachments` borraría los archivos de las tareas.
- El plan gratuito de Neon incluye 5 GB de archivos y 5 GB de transferencia al mes, compartidos con la base de datos. Al agotar la transferencia, Neon suspende la base hasta el siguiente periodo.

## Trabajo en segundo plano

La API hace este trabajo por su cuenta mientras está encendida. Su estado se guarda en PostgreSQL, así que lo pendiente se retoma al reiniciarla.

| Nombre | Qué hace | Intervalo predeterminado |
| --- | --- | --- |
| `CleanUnusedFiles` | Elimina los archivos que nadie usa | Seis horas |
| `EmptyTrash` | Elimina definitivamente las tareas con más de 30 días en la [papelera](#papelera) | Un día |
| `SendDueReminders` | Avisa a los responsables de las tareas [por vencer y vencidas](#notificaciones-de-tareas) | Una hora |
| `SendEmails` | Envía los correos de las notificaciones. Salen enseguida; el intervalo solo sirve para buscar los que dejó otra copia de la API | Seis horas |

- Si una tarea falla, queda en el registro de la API y se reintenta después de 1, 5, 15 y 60 minutos, y luego cada hora, sin pasar de su intervalo.
- Un correo se reintenta hasta cinco veces, durante unas 15 horas. Después, o si el servidor rechaza la dirección, se descarta y queda como error en el registro.
- Con `Email:Enabled` en `false` no se guardan correos. Con `SendEmails` desactivado sí se guardan, y salen al activarlo.
- Con varias copias de la API, solo una hace cada trabajo. Si se cae, otra lo puede retomar después de cinco minutos.
- Un correo puede llegar dos veces si la API se cae, o el servidor de correo deja de responder, justo después de recibirlo.
- Entre una ejecución y otra no se consulta la base de datos, para que Neon la pueda suspender. Un intervalo menor a cinco minutos la mantiene siempre activa y puede agotar las horas de cómputo del plan gratuito. Con 0.25 CU, `SendDueReminders` gasta unas 15 horas al mes si se ejecuta cada hora, o unas 5 si lo hace cada tres.

Para agregar una tarea programada, crea una clase que implemente `IScheduledJobHandler` y regístrala en `AddBackgroundWork`, en `Services.Infrastructure/DependencyInjection.cs`:

```csharp
services.AddScheduledJob<MiTarea>(configuration, "MiTarea", TimeSpan.FromHours(1));
```

La tarea se puede interrumpir y repetir, así que debe guardar su trabajo por partes completas y no rehacer lo que ya terminó.

## Ejecutar

Desde `Services/`:

```bash
dotnet restore Services.slnx
dotnet ef database update --project Services.Infrastructure --startup-project Services.Api -- --environment Development
dotnet run --project Services.Api --launch-profile https
```

| Perfil | Direcciones |
| --- | --- |
| `https` | `https://localhost:7120` y `http://localhost:5020` |
| `http` | `http://localhost:5020` |

En Development también están disponibles la documentación interactiva en `/scalar/v1` y el documento OpenAPI en `/openapi/v1.json`. Si el navegador rechaza el certificado local, ejecuta `dotnet dev-certs https --trust`.

## Compilar y probar

```bash
dotnet build Services.slnx
dotnet test tests/Services.UnitTests
```

El proyecto de pruebas aún no está incluido en `Services.slnx`, así que `dotnet test Services.slnx` no lo ejecuta.

## Migraciones

Para agregar una migración después de cambiar el modelo:

```bash
dotnet ef migrations add NombreDeLaMigracion --project Services.Infrastructure --startup-project Services.Api --output-dir Persistence/Migrations -- --environment Development
```

## Autenticación

`POST /api/auth/register` y `POST /api/auth/login` devuelven `accessToken` y `expiresAt`. Las demás rutas requieren el encabezado `Authorization: Bearer <token>`.

- El registro exige `email`, `password`, `name` y `firstSurname`. Son opcionales `secondSurname` y `phoneNumber`.
- La contraseña necesita al menos ocho caracteres, con mayúscula, minúscula, número y símbolo. Se guarda como hash PBKDF2-SHA256 con sal.
- La cuenta se bloquea 15 minutos después de cinco intentos fallidos.
- Cerrar sesión o cambiar la contraseña no invalida los tokens ya emitidos; siguen activos hasta que expiran.

```bash
curl -X POST https://localhost:7120/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"usuario@ejemplo.com","password":"Password123!"}'
```

## Permisos

Las tareas y los proyectos personales solo los ve su dueño. Cuando un proyecto pertenece a un equipo, el acceso depende del rol:

| Acción | Admin | Member | Viewer |
| --- | --- | --- | --- |
| Ver proyectos y tareas del equipo | Sí | Sí | Sí |
| Crear, editar y eliminar proyectos y tareas | Sí | Sí | No |
| Ver la papelera, restaurar tareas y eliminarlas definitivamente | Sí | Sí | No |
| Seguir tareas | Sí | Sí | Sí |
| Ser responsable de tareas | Sí | Sí | No |
| Comentar y reaccionar; editar y eliminar los comentarios propios | Sí | Sí | No |
| Eliminar comentarios de otras personas | Sí | No | No |
| Ver y descargar archivos | Sí | Sí | Sí |
| Adjuntar archivos y eliminar los propios | Sí | Sí | No |
| Eliminar archivos de otras personas | Sí | No | No |
| Crear, renombrar, ordenar y eliminar listas | Sí | Sí | No |
| Configurar los estatus y los campos personalizados de los proyectos | Sí | No | No |
| Administrar el equipo, integrantes e invitaciones | Sí | No | No |
| Consultar la auditoría | Sí | No | No |

Las invitaciones vencen a los siete días. Un equipo siempre conserva al menos un administrador.

## Endpoints

### Cuentas y usuarios

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Crear una cuenta |
| `POST` | `/api/auth/login` | Iniciar sesión |
| `POST` | `/api/auth/logout` | Cerrar sesión |
| `GET` | `/api/users/me`, `/api/users/{id}` | Consultar el perfil propio |
| `PUT` | `/api/users/me`, `/api/users/{id}` | Actualizar el perfil propio |
| `PATCH` | `/api/users/me`, `/api/users/{id}` | Actualizar solo los campos enviados |
| `PUT` | `/api/users/me/photo` | Subir o reemplazar la foto propia |
| `DELETE` | `/api/users/me/photo` | Quitar la foto propia |
| `GET` | `/api/files/{id}` | Descargar una foto de perfil, una vista previa o la imagen de un comentario |
| `GET` | `/api/users/directory` | Buscar en el directorio de usuarios |
| `GET` | `/api/users/directory/{id}` | Consultar un usuario del directorio |

### Tareas

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/tasks` | Crear una tarea o subtarea, con su lista y sus responsables |
| `GET` | `/api/tasks` | Listar las tareas accesibles |
| `GET` | `/api/tasks/{id}` | Consultar una tarea, con quién la creó y sus responsables |
| `GET` | `/api/tasks/{id}/subtasks` | Listar las subtareas de una tarea |
| `PUT` | `/api/tasks/{id}` | Actualizar una tarea, sus responsables, moverla de lista o proyecto, o convertirla en subtarea |
| `PATCH` | `/api/tasks/{id}/status` | Cambiar el estatus, con `statusId` o con el grupo en `status` |
| `DELETE` | `/api/tasks/{id}` | Mover una tarea y sus subtareas a la [papelera](#papelera) |
| `GET` | `/api/tasks/{id}/move-preview?projectId=` | Consultar qué [campos personalizados](#campos-personalizados) conserva o pierde al moverla; sin `projectId`, al sacarla de su proyecto |
| `GET` | `/api/tasks/{id}/history` | Listar los cambios de una tarea, del más reciente al más antiguo |
| `GET` | `/api/tasks/{taskId}/dependencies` | Listar las tareas a las que espera y las que bloquea |
| `GET` | `/api/tasks/{taskId}/dependencies/candidates?search=` | Buscar hasta 20 tareas con las que se puede relacionar |
| `POST` | `/api/tasks/{taskId}/dependencies` | Agregar una dependencia, con `type` y `taskId` |
| `DELETE` | `/api/tasks/{taskId}/dependencies/{dependencyId}` | Quitar una dependencia |
| `GET` | `/api/tasks/{taskId}/links` | Listar las tareas relacionadas y duplicadas |
| `GET` | `/api/tasks/{taskId}/links/candidates?search=` | Buscar hasta 20 tareas que todavía no están vinculadas |
| `POST` | `/api/tasks/{taskId}/links` | Vincular otra tarea, con `type` y `taskId` |
| `DELETE` | `/api/tasks/{taskId}/links/{linkId}` | Quitar un vínculo |
| `GET` | `/api/tasks/{taskId}/checklists` | Listar las listas de verificación, con sus elementos |
| `POST` | `/api/tasks/{taskId}/checklists` | Crear una lista de verificación |
| `PUT` | `/api/tasks/{taskId}/checklists/{checklistId}` | Renombrarla o moverla, con `position` |
| `DELETE` | `/api/tasks/{taskId}/checklists/{checklistId}` | Eliminarla con sus elementos |
| `POST` | `/api/tasks/{taskId}/checklists/{checklistId}/items` | Agregar un elemento |
| `PATCH` | `/api/tasks/{taskId}/checklists/{checklistId}/items/{itemId}` | Cambiar su texto, completarlo o moverlo |
| `DELETE` | `/api/tasks/{taskId}/checklists/{checklistId}/items/{itemId}` | Eliminar un elemento |
| `GET` | `/api/tasks/{taskId}/followers` | Listar quiénes siguen una tarea |
| `POST` | `/api/tasks/{taskId}/followers/me` | Seguir una tarea |
| `DELETE` | `/api/tasks/{taskId}/followers/me` | Dejar de seguir una tarea |
| `GET` | `/api/tasks/{taskId}/mentions` | Listar las menciones de una tarea y de sus comentarios |
| `GET` | `/api/tasks/{taskId}/comments` | Listar los comentarios, del más reciente al más antiguo |
| `POST` | `/api/tasks/{taskId}/comments` | Comentar una tarea |
| `PUT` | `/api/tasks/{taskId}/comments/{commentId}` | Editar un comentario propio |
| `DELETE` | `/api/tasks/{taskId}/comments/{commentId}` | Eliminar un comentario |
| `POST` | `/api/tasks/{taskId}/comments/{commentId}/reactions` | Reaccionar con un emoji |
| `DELETE` | `/api/tasks/{taskId}/comments/{commentId}/reactions?emoji=` | Quitar una reacción propia |
| `POST` | `/api/tasks/{taskId}/images` | Subir una imagen para un comentario |
| `GET` | `/api/tasks/{taskId}/attachments` | Listar los archivos adjuntos |
| `POST` | `/api/tasks/{taskId}/attachments?name=` | Adjuntar un archivo |
| `GET` | `/api/tasks/{taskId}/attachments/{attachmentId}` | Descargar un archivo adjunto |
| `DELETE` | `/api/tasks/{taskId}/attachments/{attachmentId}` | Eliminar un archivo adjunto |

### Papelera

| Método | Ruta | Descripción |
| --- | --- | --- |
| `GET` | `/api/trash` | Listar las tareas eliminadas, de la más reciente a la más antigua; acepta `page`, `pageSize`, `projectId` y `search` |
| `GET` | `/api/trash/{id}` | Consultar una tarea eliminada |
| `POST` | `/api/trash/{id}/restore` | Restaurar una tarea y las subtareas que se eliminaron con ella |
| `DELETE` | `/api/trash/{id}` | Eliminarla definitivamente, con todas sus subtareas |

### Proyectos

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/projects` | Crear un proyecto personal o de equipo |
| `GET` | `/api/projects` | Listar proyectos; acepta `teamId` y `status` |
| `GET` | `/api/projects/key-suggestion?name=` | Sugerir una [clave](#clave-e-identificador) libre; acepta `teamId` |
| `GET` | `/api/projects/{id}` | Consultar un proyecto |
| `PUT` | `/api/projects/{id}` | Actualizar un proyecto |
| `PATCH` | `/api/projects/{id}/status` | Archivar, cerrar o reactivar un proyecto |
| `DELETE` | `/api/projects/{id}` | Eliminar un proyecto sin tareas; `includeTrash=true` confirma que se eliminan también las que están en la papelera |
| `GET` | `/api/projects/{id}/tasks` | Listar las tareas del proyecto |
| `GET` | `/api/projects/{id}/summary` | Consultar totales y avance |
| `GET` | `/api/projects/{id}/statuses` | Listar los estatus del proyecto y cuántas tareas tienen |
| `POST` | `/api/projects/{id}/statuses` | Crear un estatus |
| `PUT` | `/api/projects/{id}/statuses/{statusId}` | Cambiar nombre, color o posición |
| `DELETE` | `/api/projects/{id}/statuses/{statusId}` | Eliminar un estatus; `moveTo` indica cuál recibe sus tareas |
| `GET` | `/api/projects/{id}/lists` | Listar las listas del proyecto y cuántas tareas tienen |
| `POST` | `/api/projects/{id}/lists` | Crear una lista al final |
| `PUT` | `/api/projects/{id}/lists/{listId}` | Cambiar nombre o posición |
| `DELETE` | `/api/projects/{id}/lists/{listId}` | Eliminar una lista; sus tareas quedan en el proyecto, sin lista |
| `GET` | `/api/projects/{id}/fields` | Listar los campos personalizados y cuántas tareas tienen valor en ellos |
| `POST` | `/api/projects/{id}/fields` | Crear un campo al final, con `name`, `type`, `isRequired` y, si es una lista, `options` |
| `PUT` | `/api/projects/{id}/fields/{fieldId}` | Cambiar nombre, posición, opciones o si es obligatorio |
| `DELETE` | `/api/projects/{id}/fields/{fieldId}` | Eliminar un campo y sus valores |

### Equipos

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/teams` | Crear un equipo |
| `GET` | `/api/teams` | Listar los equipos propios |
| `GET` | `/api/teams/{id}` | Consultar un equipo |
| `PUT` | `/api/teams/{id}` | Actualizar un equipo |
| `DELETE` | `/api/teams/{id}` | Eliminar un equipo sin proyectos |
| `GET` | `/api/teams/{id}/members` | Listar integrantes |
| `PUT` | `/api/teams/{id}/members/{memberUserId}/role` | Cambiar el rol de un integrante |
| `DELETE` | `/api/teams/{id}/members/{memberUserId}` | Quitar a un integrante |
| `GET` | `/api/teams/{id}/invitations` | Listar las invitaciones del equipo |
| `POST` | `/api/teams/{id}/invitations` | Invitar por correo electrónico |
| `DELETE` | `/api/teams/{id}/invitations/{invitationId}` | Revocar una invitación |
| `GET` | `/api/teams/invitations/mine` | Listar mis invitaciones pendientes |
| `POST` | `/api/teams/invitations/{invitationId}/accept` | Aceptar una invitación |
| `POST` | `/api/teams/invitations/{invitationId}/reject` | Rechazar una invitación |
| `GET` | `/api/teams/{teamId}/mentions/search` | Buscar integrantes para mencionar |
| `GET` | `/api/teams/{teamId}/audit-logs` | Consultar la auditoría |

### Actividad y notificaciones

| Método | Ruta | Descripción |
| --- | --- | --- |
| `GET` | `/api/activity` | Consultar la actividad; filtra por equipo, proyecto o tipo |
| `GET` | `/api/notifications` | Listar notificaciones |
| `GET` | `/api/notifications/unread-count` | Contar las no leídas |
| `POST` | `/api/notifications/{id}/read` | Marcar una como leída |
| `POST` | `/api/notifications/read-all` | Marcar todas como leídas |
| `DELETE` | `/api/notifications/{id}` | Eliminar una notificación |
| `GET` | `/api/notifications/preferences` | Consultar las preferencias de correo |
| `PUT` | `/api/notifications/preferences` | Actualizar las preferencias de correo |

### Tiempo real

| Método | Ruta | Descripción |
| --- | --- | --- |
| `GET` | `/api/realtime` | Recibir un aviso de cada cambio, por [una conexión que queda abierta](#avisos-en-tiempo-real) |

Los contratos completos de cada petición y respuesta están en Scalar.

## Detalles de uso

### Consultar tareas

| Parámetro | Valores | Predeterminado |
| --- | --- | --- |
| `Page` | Desde 1 | 1 |
| `PageSize` | De 1 a 100 | 10 |
| `Status` | Grupo del estatus: `1` pendiente, `2` activo, `3` terminado | Todos |
| `StatusId` | Identificador de un estatus del proyecto | Todos |
| `Priority` | `1` Low, `2` Medium, `3` High, `4` Urgent | Todas |
| `AssigneeId` | Identificador de una persona responsable | Todas |
| `AssignedToMe` | `true` para ver solo las tareas asignadas a quien consulta. No se combina con `AssigneeId` ni con `Unassigned` | `false` |
| `Unassigned` | `true` para ver solo las tareas sin asignar. No se combina con `AssigneeId` | `false` |
| `ListId` | Identificador de una lista del proyecto | Todas |
| `WithoutList` | `true` para ver solo las tareas sin lista. No se combina con `ListId` | `false` |
| `IncludeSubtasks` | `true` para agregar las subtareas | `false` |
| `WithoutProject` | `true` para ver solo las tareas sin proyecto. Solo en `/api/tasks` | `false` |
| `Search` | Texto del título, hasta 200 caracteres, o un [identificador](#clave-e-identificador) completo, como `WEB-42` | Ninguno |
| `SortBy` | `createdAt`, `title`, `dueDate`, `priority`, `status` | `createdAt` |
| `SortDirection` | `asc`, `desc` | `desc` |

### Estatus

Cada proyecto define hasta 20 estatus y empieza con Pendiente, En progreso y Completada. Cada uno pertenece a un grupo fijo: pendiente, activo o terminado. El resumen y el avance usan el grupo.

- El proyecto siempre conserva al menos un estatus pendiente y uno terminado. El grupo de un estatus no cambia después de crearlo.
- Para eliminar un estatus con tareas hay que indicar `moveTo`; sin él, la API responde `409`. Las que están en la [papelera](#papelera) no lo exigen.
- Al crear o editar una tarea, `statusId` elige un estatus y `status`, el primero de un grupo. Sin ellos, una tarea nueva empieza en el primer estatus pendiente.
- Al mover una tarea de proyecto sin indicar su estatus, pasa al del mismo nombre dentro de su grupo, al primero del grupo o, si el grupo está vacío, al primero pendiente.
- Las tareas sin proyecto no tienen `statusId` y usan los tres grupos.

### Listas

Una lista agrupa tareas de un proyecto. Es opcional: los proyectos empiezan sin listas y pueden tener hasta 50.

- Al crear o editar una tarea, `listId` elige una lista de su proyecto. Sin él, la tarea queda sin lista, también al editarla.
- Una tarea sin proyecto no puede tener lista, y la API rechaza la lista de otro proyecto.
- Al mover una tarea de proyecto, sale de su lista, salvo que `listId` indique una del nuevo proyecto.

### Campos personalizados

Cada proyecto puede tener hasta 30 campos propios. El tipo no cambia después de crearlos:

| `type` | Tipo | `value` en una tarea |
| --- | --- | --- |
| `1` | Texto | Una línea de hasta 500 caracteres |
| `2` | Número | Número menor que 100,000,000,000, con hasta 4 decimales |
| `3` | Fecha | `AAAA-MM-DD`, sin hora |
| `4` | Lista | `id` de una de sus opciones, que pueden ser hasta 50 |
| `5` | Casilla | `true` o `false`; sin marcar equivale a vacía |
| `6` | Persona | `id` de cualquier integrante del equipo o, en un proyecto personal, de su dueño |
| `7` | Enlace | Dirección `http` o `https` |

- Al crear o editar una tarea, `customFields` lleva `fieldId` y `value`. Al editar, los campos que no se envían conservan su valor, y `null` lo quita.
- Un campo obligatorio se exige al crear la tarea, al cambiarla de proyecto y al editarla con `customFields`, no al cambiar su estatus. Una casilla no puede ser obligatoria.
- En `PUT`, las opciones con `id` se conservan y las que faltan se eliminan junto con sus valores. Sin `options`, no cambian.
- Al mover una tarea de proyecto, conserva los valores que tienen un campo del mismo nombre y tipo en el nuevo. Los demás se pierden, también los de sus subtareas.
- Cuando alguien sale del equipo, se quita de los campos de sus tareas.

Necesitan la migración `AddCustomFields`. Aplícala con la API detenida.

### Clave e identificador

Cada proyecto tiene una clave corta, y sus tareas, un identificador formado con ella y un número consecutivo, por ejemplo `WEB-42`.

- La clave tiene de 2 a 10 letras de la A a la Z o números, y empieza con letra. Es única dentro del equipo, o entre los proyectos personales de su dueño. Dos equipos sí pueden usar la misma.
- `key` es opcional. Al crear un proyecto sin ella, se usa la sugerida: las iniciales del nombre o, si es una sola palabra, sus primeras letras. Al editarlo sin ella, se conserva la actual.
- Las subtareas también reciben número. Los números no se reutilizan, aunque se elimine la tarea. Las tareas sin proyecto no tienen identificador.
- Al cambiar de proyecto, una tarea y sus subtareas reciben números nuevos. Si regresan, recuperan los que tenían.
- `Search` también encuentra una tarea por sus identificadores anteriores, después de moverla o de cambiar la clave del proyecto. Para encontrar una subtarea hace falta `IncludeSubtasks`.
- Una clave anterior queda reservada para su proyecto, y se libera al eliminarlo.

Aplica la migración `AddTaskIdentifiers` con la API detenida. Numera las tareas que ya existen por fecha de creación, y después de ella una versión anterior de la API no puede crear proyectos ni tareas en ellos.

### Subtareas

Una subtarea es una tarea con una tarea principal. Hay un solo nivel, con hasta 100 subtareas por tarea.

- Al crear o editar una tarea, `parentTaskId` elige su tarea principal. Sin él, no es una subtarea, también al editarla.
- Una subtarea siempre está en el proyecto y la lista de su tarea principal. No hace falta enviarlos, y la API rechaza otros distintos. Si la principal cambia de proyecto o de lista, sus subtareas van con ella.
- `subtaskCount` y `completedSubtaskCount` dan el avance de la principal. Terminarla no cambia sus subtareas.
- Los listados, el resumen del proyecto y el conteo de las listas solo toman en cuenta tareas principales. El conteo de los estatus incluye las subtareas.
- Una tarea con subtareas no se puede convertir en subtarea.
- Las subtareas de una tarea sin proyecto son del dueño de esa tarea.

### Papelera

Una tarea eliminada pasa 30 días en la papelera y después se borra sola, con sus comentarios, archivos e historial. Mientras tanto no aparece en listas, búsquedas, resúmenes ni avisos, y sus rutas en `/api/tasks/{id}` responden `404`.

- Solo ven las tareas eliminadas de un equipo quienes las pueden restaurar: los roles Admin y Member. Las personales, su dueño.
- Al restaurarla recupera todos sus datos, también sus dependencias y vínculos con tareas que siguen existiendo. Si su estatus o su lista se eliminaron, queda en otro estatus del mismo grupo o sin lista.
- Al eliminar una tarea, sus subtareas van con ella y regresan con ella. Una subtarea que ya estaba en la papelera no regresa, y no se puede restaurar antes que su tarea principal.
- Si una dependencia o un vínculo que está en la papelera formaría un ciclo o una duplicada no válida con uno nuevo, se quita.
- En un proyecto archivado o cerrado no se puede restaurar ni eliminar a mano, pero el plazo sigue corriendo.
- El plazo es fijo, en `TaskItem.TrashRetention`, para que dos API con la misma base de datos no usen plazos distintos.
- `EmptyTrash` revisa una vez al día, así que una tarea puede quedar hasta un día más. Con el trabajo desactivado, nada se borra solo.

Necesita la migración `AddTrash`. Aplícala con la API detenida. Una versión anterior de la API sigue funcionando después de ella, pero muestra las tareas de la papelera como si no se hubieran eliminado, y lo que elimina no pasa por la papelera.

### Responsables

Al crear o editar una tarea, `assigneeIds` indica quiénes son sus responsables.

- En un proyecto de equipo solo se acepta a integrantes con rol Admin o Member. Una lista vacía deja la tarea sin asignar.
- Una tarea personal siempre está asignada a su dueño, y la API rechaza cualquier otra lista.
- Sin `assigneeIds`, una tarea nueva de equipo queda sin asignar. Al editarla o moverla de proyecto, conserva a quienes todavía se pueden asignar.
- Quien sale del equipo, o pasa a Viewer, deja de ser responsable de todas las tareas de ese equipo.

### Fechas reales

`startedAt` y `completedAt` dicen cuándo se empezó y se terminó una tarea. Las calcula la API según el grupo del estatus, y no se pueden enviar.

- `startedAt` se guarda la primera vez que la tarea sale del grupo pendiente, y ya no cambia.
- `completedAt` se guarda al llegar al grupo terminado. Al reabrir la tarea se borra, y al terminarla de nuevo se guarda la nueva fecha.
- Una tarea que pasa de pendiente a terminada recibe las dos con el mismo valor.
- Las tareas anteriores a la migración `AddTaskTracking` no tienen estas fechas, porque no se sabe cuándo ocurrieron. Las reciben con sus próximos cambios de estatus.

### Historial

Cada edición guarda quién la hizo, cuándo, y el valor anterior y el nuevo de cada campo que cambió: título, descripción, estatus, prioridad, fecha límite, proyecto, lista, tarea principal, responsables, dependencias, vínculos y campos personalizados. Lo puede consultar cualquier persona con acceso a la tarea.

- La respuesta trae hasta `pageSize` ediciones, de 1 a 100, y `nextCursor`, que se envía en `cursor` para pedir las anteriores.
- Los valores se guardan como texto. Si después cambia el nombre de un proyecto o de una persona, el historial conserva el que tenía. La fecha límite llega en ISO 8601, y la prioridad, con su número.
- Los campos personalizados llegan en `customFieldName` y `customFieldType`, con el nombre que tenían.
- También se guardan los cambios por eliminar un estatus, una lista, un campo personalizado o una de sus opciones, y los que recibe una subtarea al mover su tarea principal.
- Al mover una tarea a otro equipo, los valores del equipo anterior llegan ocultos, con `oldValueHidden` o `newValueHidden`, a quien no pertenece a él.
- El historial empieza con la migración `AddTaskTracking` y se elimina al borrar definitivamente la tarea.

Para registrar un campo nuevo de la tarea, agrégalo a `TaskField` y a `TaskSnapshot`, y su etiqueta a `taskFieldLabels` en la web.

### Dependencias

Una tarea puede esperar a otras y bloquear a otras. En `type`, `1` significa que la tarea de la ruta espera a `taskId`, y `2`, que la bloquea.

- Las dos tareas deben ser del mismo equipo, aunque sean de proyectos distintos, o tareas personales del mismo dueño. También se pueden relacionar subtareas.
- La API rechaza las dependencias repetidas y las que formarían un ciclo, y el mensaje dice cuáles ya lo impiden.
- Cada tarea puede tener hasta 50 dependencias.
- `openBlockerCount` dice a cuántas tareas sin terminar espera. La API no impide cambiar el estatus de una tarea bloqueada.
- Si una tarea pasa a otro equipo o a un espacio personal, pierde las dependencias con las que se quedan. Si está en la [papelera](#papelera), no se muestran ni la bloquean.

Las fechas reales, el historial y las dependencias necesitan la migración `AddTaskTracking`. Aplícala con la API detenida.

### Tareas relacionadas y duplicadas

En `type`, `1` significa que las dos tareas están relacionadas; `2`, que la tarea de la ruta es una duplicada de `taskId`, y `3`, que es su original.

- Se vinculan tareas del mismo equipo o tareas personales del mismo dueño, igual que en las dependencias. Hay un solo vínculo entre cada par, y hasta 50 por tarea.
- Una duplicada tiene una sola original, y la original no puede ser a su vez una duplicada.
- Vincular una duplicada no cambia su estatus.
- Si una tarea cambia de equipo, se quitan sus vínculos. Mientras está en la [papelera](#papelera), no se muestran.

### Listas de verificación

Una tarea puede tener hasta 10 listas de verificación, con hasta 100 elementos cada una. No son subtareas: sus elementos no tienen responsables, fechas ni estatus.

- `position` empieza en 0. Al mover una lista o un elemento, los demás se recorren.
- `checklistItemCount` y `completedChecklistItemCount` dan el avance de todas las listas de la tarea.
- Completar todos los elementos no cambia el estatus de la tarea. Sus cambios no se guardan en el historial.

### Estado del proyecto

`PATCH /api/projects/{id}/status` recibe `status`: `1` activo, `2` archivado o `3` cerrado. Lo pueden cambiar los roles Admin y Member, de cualquiera a cualquiera.

- Un proyecto archivado o cerrado es de solo lectura, con sus listas, estatus, campos personalizados, tareas, comentarios, archivos, listas de verificación y vínculos. Al intentar cambiarlos, la API responde `403`. Seguir una tarea sí se permite.
- Sus tareas no aparecen en `GET /api/tasks` ni en las búsquedas para vincular, y no envían avisos de fechas. Se siguen viendo en `GET /api/projects/{id}/tasks`.
- Una dependencia o un vínculo con una tarea de un proyecto activo se puede quitar desde esa otra tarea. Una tarea archivada sin terminar sigue bloqueando a las que la esperan.
- `GET /api/projects` devuelve todos; `status` filtra por uno.

Las listas de verificación, los vínculos y el estado de los proyectos necesitan la migración `AddChecklistsLinksAndProjectStatus`. Aplícala con la API detenida. Los proyectos que ya existen quedan activos.

### Seguidores

Quien crea una tarea, es su responsable o la comenta la sigue de forma automática. Cualquier persona con acceso, también un Viewer, puede seguirla o dejar de seguirla.

- Cada razón automática se aplica una sola vez por persona y tarea. Quien deja de seguirla no se vuelve a agregar por la misma razón, pero sí por una nueva.
- Dejar de ser responsable o eliminar un comentario no cambia el seguimiento.
- Quien sale del equipo deja de seguir todas sus tareas. Si una tarea pasa a otro equipo o a un proyecto personal, solo la siguen quienes todavía tienen acceso.
- Las subtareas tienen sus propios seguidores.
- Quien sigue una tarea recibe una notificación por cada comentario nuevo.

### Notificaciones de tareas

| Qué pasa | Quién recibe el aviso |
| --- | --- |
| Asignan una tarea de equipo | Cada responsable nuevo |
| Comentan una tarea | Quienes la siguen |
| Faltan dos días o menos para la fecha límite | Sus responsables |
| La tarea venció, desde el día siguiente a la fecha límite | Sus responsables |

- Nadie recibe avisos de sus propias asignaciones o comentarios. Los de fechas llegan también a quien puso la fecha.
- Cada cambio avisa una sola vez a cada persona. En un comentario, la mención reemplaza al aviso del comentario; al guardar una tarea, la asignación reemplaza al de la mención.
- Los avisos de fechas se envían desde las 8 AM de cada persona, según `timeZone` en su perfil, que la web guarda sola. Sin ese dato se usa UTC.
- Cada aviso de fecha se envía una vez por persona, tarea y fecha límite. Si la fecha cambia, se calcula con la nueva.
- No se avisa de tareas terminadas ni de las que vencieron hace más de dos días.
- En las preferencias de correo, `emailForAssignments`, `emailForComments` y `emailForDueDates` conservan su valor si no se envían.

### Avisos en tiempo real

`GET /api/realtime` responde con `text/event-stream` (Server-Sent Events) y no termina. Cada mensaje es un JSON con `type` y los identificadores de lo que cambió. No incluye el contenido: quien lo recibe lo pide a la ruta de siempre, que revisa los permisos.

| `type` | Qué pasó | Identificadores |
| --- | --- | --- |
| `ready` | La conexión ya recibe avisos. Es siempre el primero | Ninguno |
| `ping` | Nada; mantiene viva la conexión cada 25 segundos | Ninguno |
| `task` | Una tarea se creó, cambió, se eliminó o se restauró. Sin identificadores, pudieron ser varias | `taskId`, `parentTaskId`, `projectId` |
| `comments`, `attachments`, `followers` | Cambiaron los comentarios, archivos o seguidores de una tarea | `taskId`, `parentTaskId`, `projectId` |
| `project` | Cambió un proyecto, sus estatus, sus listas o sus campos personalizados | `projectId` |
| `notifications` | Cambiaron las notificaciones propias | Ninguno |
| `access` | La persona entró a un equipo, salió de él o cambió de rol | Ninguno |

- Los cambios de un equipo llegan a sus integrantes, y los personales, solo a su dueño. También los recibe quien los hizo.
- Los avisos no se guardan. Al reconectarse, hay que pedir los datos de nuevo.
- La conexión se cierra cuando vence el token, cuando se apaga la API o si el cliente no alcanza a leer los avisos.
- Las conexiones están en la memoria de cada copia de la API. Con varias copias, cada una avisa solo a quienes están conectados a ella.
- Un proxy delante de la API no debe acumular la respuesta ni cerrarla antes de 25 segundos sin datos.

### Comentarios

Cualquiera con acceso a una tarea o subtarea puede leer sus comentarios.

- `body` es Markdown, de hasta 5,000 caracteres. La API lo guarda como texto, así que quien lo muestre debe evitar el HTML y los enlaces peligrosos.
- La lista acepta `pageSize`, de 1 a 100, y `cursor`. Para pedir los anteriores se envía el `nextCursor` de la última respuesta, que es `null` si no hay más.
- `editedAt` es `null` si el texto nunca cambió. Reaccionar no lo cambia.
- Las reacciones disponibles son 👍 👎 ❤️ 🎉 😄 😮 😢 👀. Repetir una, o quitar una que no existe, no cambia nada.
- Eliminar un comentario es definitivo. Si un administrador elimina el de otra persona, queda en la auditoría sin su texto.
- Para agregar una imagen, se envía como cuerpo a `POST /api/tasks/{taskId}/images`, en JPEG, PNG o WebP de hasta 10 MB. La API la reduce a 1,600 píxeles por lado, le quita los metadatos y devuelve su `url`, que se usa en el texto: `![Descripción](/media/{id})`.
- Un comentario puede tener hasta 10 imágenes, y solo de su misma tarea. Una imagen que ningún comentario usa se elimina después de un día.

### Archivos adjuntos

Cualquiera con acceso a una tarea o subtarea puede ver y descargar sus archivos.

- El cuerpo de la petición es el archivo, y `name` su nombre con extensión. Cada uno puede pesar hasta 10 MB, y cada tarea puede tener 20.
- Se aceptan JPEG, PNG, WebP, GIF, PDF, Word, Excel, PowerPoint, OpenDocument, TXT, CSV, Markdown y ZIP. La API compara la extensión con el contenido, pero no revisa lo que hay dentro de un ZIP ni busca virus.
- `previewUrl` es la ruta en la web de una versión reducida de la imagen. Es `null` en los demás archivos, en los GIF y en las imágenes que no se pueden abrir.
- Eliminar un archivo es definitivo. Si un administrador elimina el de otra persona, queda en la auditoría.
- Al eliminar una tarea, sus archivos dejan de estar disponibles. Regresan si se restaura; si se elimina definitivamente, su contenido se borra en la siguiente limpieza.

### Actualización del perfil

- Con `PATCH`, los campos ausentes no cambian. `phoneNumber`, `profilePhotoUrl` y `secondSurname` se borran al enviarlos como `null`. `timeZone` acepta un nombre de la base de datos IANA, como `America/Mexico_City`.
- Con `PUT`, `phoneNumber` y `profilePhotoUrl` se conservan si no se envían y se borran con `null`. Si se envía algún campo del nombre, se reconstruye el nombre completo.
- La foto se sube con `PUT /api/users/me/photo`, con la imagen JPEG, PNG o WebP como cuerpo, de hasta 5 MB y 40 megapíxeles. La API la recorta a 512 × 512 y le quita los metadatos. `profilePhotoUrl` devuelve su ruta en la web, `/media/{id}`.
- `PUT` y `PATCH` rechazan un `profilePhotoUrl` nuevo. Las direcciones externas que ya existían se conservan.
- La contraseña se cambia con `newPassword` o `password`. En ambos casos `currentPassword` es obligatorio: sin él la API responde `400`, y `401` si es incorrecto.

### Menciones

Al crear o editar una tarea de un proyecto de equipo, `@usuario` en el título o la descripción notifica al integrante. El identificador es la parte del correo anterior a la arroba.

En los comentarios funciona igual, y avisa aunque la persona ya esté mencionada en la tarea o en otro comentario. Al editar un comentario solo se avisa a quienes no estaban mencionados en él.

## Licencia

Solo uso personal y no comercial. Consulta [LICENSE.md](../LICENSE.md).

[Volver al README principal](../README.md)
