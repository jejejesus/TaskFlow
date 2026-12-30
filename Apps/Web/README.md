# TaskFlow Web

Aplicación web de TaskFlow. Está hecha con Next.js 16 (App Router), React 19 y Tailwind CSS 4, y obtiene todos sus datos de la [API de TaskFlow](../../Services/README.md).

## Requisitos

- Node.js 20.9 o posterior.
- pnpm; la versión está fijada en `packageManager`, dentro de `package.json`.
- La API de TaskFlow en ejecución.

## Ejecutar en desarrollo

```bash
pnpm install
pnpm dev
```

La aplicación abre en `http://localhost:3000`. Si no hay sesión, redirige a `/login` y, al entrar, vuelve a la página que se intentó abrir.

## Configuración

| Variable | Valor predeterminado | Uso |
| --- | --- | --- |
| `API_BASE_URL` | `https://localhost:7120/api` | Dirección de la API. Si falta `/api` al final, se agrega sola. |

Para cambiarla, crea `Apps/Web/.env.local`, que Git ignora:

```env
API_BASE_URL=http://localhost:5020/api
```

En desarrollo se aceptan certificados autofirmados, pero solo cuando la API está en `localhost`, `127.0.0.1` o `[::1]`. En cualquier otro caso, la API necesita un certificado válido.

## Comandos

| Comando | Acción |
| --- | --- |
| `pnpm dev` | Inicia el servidor de desarrollo |
| `pnpm build` | Genera la versión de producción y revisa los tipos |
| `pnpm start` | Sirve la versión generada por `pnpm build` |
| `pnpm exec oxlint` | Revisa las reglas de código |
| `pnpm exec oxfmt --check` | Revisa el formato |
| `pnpm exec oxfmt` | Aplica el formato |

Todavía no hay pruebas automatizadas para la web.

## Rutas

| Ruta | Estado | Contenido |
| --- | --- | --- |
| `/login`, `/register` | Lista | Acceso y creación de cuenta |
| `/` | Parcial | Resumen, tareas asignadas a la persona que faltan por terminar y proyectos |
| `/my-tasks?view=kanban` | Lista | Tareas asignadas a la persona o, con `scope=all`, todas a las que tiene acceso, en un tablero por grupo de estatus, con arrastre mediante puntero o teclado |
| `/my-tasks?view=list` | Lista | Las mismas tareas en una tabla con búsqueda por título o identificador, filtros por proyecto, estatus, prioridad y responsable, orden y paginación |
| `/tasks/[id]` | Lista | Datos de una tarea y sus campos personalizados, quiénes la siguen, sus subtareas con avance, sus listas de verificación, sus dependencias, sus tareas relacionadas y duplicadas, sus archivos adjuntos, sus comentarios y su historial de cambios, con enlace para compartir, edición, cambio de estatus, duplicado, conversión en subtarea y eliminación. Si está en la papelera, permite restaurarla |
| `/projects` | Lista | Tarjetas con búsqueda, creación, edición, archivado, cierre y eliminación. Las pestañas separan los activos, archivados y cerrados |
| `/projects/[id]?view=kanban` | Lista | Resumen del proyecto y sus tareas en kanban, con una columna por estatus, o lista. Quien administra puede configurar los estatus y los campos personalizados, y quien puede editar administra las listas. `list` filtra por una lista, o por las tareas sin lista con `none` |
| `/teams` | Lista | Equipos propios, con creación, edición y eliminación, e invitaciones recibidas |
| `/teams/[id]` | Lista | Proyectos, integrantes y roles; los administradores también gestionan las invitaciones |
| `/teams/[id]/audit` | Lista | Auditoría del equipo con filtros y paginación, solo para administradores |
| `/activity` | Lista | Actividad propia y de los equipos, con filtros por equipo, proyecto y tipo, y paginación |
| `/notifications` | Lista | Notificaciones con filtros y paginación, para marcar como leídas o eliminar |
| `/trash` | Lista | Tareas eliminadas en los últimos 30 días, con quién las eliminó y cuándo, búsqueda y paginación, para restaurarlas o eliminarlas definitivamente. Un Lector no ve las de su equipo |
| `/account` | Lista | Perfil y cambio de contraseña |
| `/account?tab=preferences` | Lista | Preferencias de notificaciones por correo |

El selector de la barra lateral elige el espacio personal o un equipo, y se guarda en la cookie `workspace`. La barra lateral y `/projects` muestran solo los proyectos de ese espacio; la barra muestra hasta cinco, solo activos. Las tareas de un proyecto archivado o cerrado son de solo lectura y no aparecen en el inicio ni en `/my-tasks`. El inicio, `/my-tasks` y `/activity` reúnen todos los espacios. La campana del encabezado muestra cuántas notificaciones hay sin leer y abre un Popover con las cinco más recientes. El contador se actualiza solo. Junto a ella, "Crear tarea" o la tecla `C` abren el formulario sobre cualquier página; en un proyecto empieza con ese proyecto y la lista seleccionada. "Crear otra" deja el formulario abierto para seguir capturando. Al escribir `@` en el título o la descripción de una tarea de un proyecto de equipo, el formulario sugiere integrantes; los comentarios también. Los comentarios aceptan Markdown: el HTML se muestra como texto. Las imágenes se pegan, se arrastran o se eligen, y se guardan en TaskFlow; las de otros sitios se muestran como enlaces. Las tareas de equipo pueden tener varios responsables, que se eligen en el formulario; el inicio, la lista y el kanban muestran sus fotos o iniciales. En la página de una tarea de equipo, cualquier integrante puede seguirla o dejar de seguirla. El inicio, la lista, el kanban y la página de cada tarea muestran su identificador, como `WEB-42`, que se copia con un clic; las tareas sin proyecto no tienen. Su clave se elige en el formulario del proyecto, que sugiere una a partir del nombre. La lista y el kanban muestran solo tareas principales, con el avance de sus subtareas, salvo en las tareas asignadas a la persona, que incluyen sus subtareas; al buscar o filtrar en la lista por estatus, prioridad o responsable, también aparecen las subtareas que coinciden. Al terminar una tarea con subtareas abiertas, o al empezar o terminar una que espera a otra, la web pide confirmar. Al eliminar una tarea, el aviso permite deshacerlo durante 10 segundos. Las tareas que esperan a otra sin terminar se marcan como bloqueadas. El inicio, la lista y el kanban señalan las tareas vencidas y las que vencen en los próximos dos días, según la zona horaria del navegador. La web guarda esa zona en la cuenta, para que los avisos de fechas límite lleguen por la mañana de cada persona. El buscador del encabezado aún no tiene función.

## Estructura

```text
src/
├── actions/              # Server Actions: archivos, autenticación, campos personalizados, comentarios, cuenta, dependencias, equipos, espacios, historial, listas de verificación, menciones, notificaciones, papelera, proyectos, tareas y vínculos
├── app/
│   ├── (auth)/           # Acceso y registro
│   ├── (protected)/      # Páginas que requieren sesión
│   ├── api/events/       # Avisos en tiempo real
│   ├── api/tasks/[id]/   # Subida y descarga de archivos
│   └── media/[id]/       # Fotos e imágenes guardadas en la API
├── components/
│   ├── activity-page/    # Lista y filtros de la actividad
│   ├── account-page/     # Perfil, contraseña y preferencias
│   ├── auth/             # Formularios de acceso y registro
│   ├── main-page/        # Secciones del inicio
│   ├── my-tasks-page/    # Lista, kanban y formulario de tareas
│   ├── notifications-page/ # Lista y filtros de notificaciones
│   ├── notifications-popover/ # Notificaciones recientes que abre la campana
│   ├── project-detail-page/ # Encabezado, resumen, estatus, listas y campos de un proyecto
│   ├── projects-page/    # Tarjetas y formulario de proyectos
│   ├── quick-create/     # Botón y atajo para crear tareas desde cualquier página
│   ├── realtime/         # Conexión en tiempo real
│   ├── team-audit-page/  # Tabla y filtros de la auditoría
│   ├── team-detail-page/ # Proyectos, integrantes e invitaciones de un equipo
│   ├── teams-page/       # Tarjetas, formulario e invitaciones recibidas
│   ├── trash-page/       # Lista de la papelera y sus acciones
│   ├── sidebar/          # Navegación lateral
│   └── ui/               # Componentes base (shadcn sobre Base UI)
├── hooks/
├── lib/
│   ├── api/              # Cliente de la API y tipos
│   └── util/             # Etiquetas, estilos y utilidades
└── proxy.ts              # Redirecciones según la sesión
```

## Cómo se comunica con la API

- El navegador no llama a la API. Las páginas y las Server Actions lo hacen desde el servidor con `serverApiFetch`, en `src/lib/api/server.ts`.
- `/media/{id}` entrega las fotos e imágenes que guarda la API, porque el navegador no tiene el token para pedirlas.
- `/api/tasks/{id}/attachments` y `/api/tasks/{id}/images` pasan los archivos a la API. No son Server Actions porque estas no informan el progreso de la subida.
- `/api/events` pasa los [avisos en tiempo real](#tiempo-real) de la API.
- El JWT se guarda en la cookie `auth_token`, que es `httpOnly`, por lo que el código del navegador no puede leerla.
- `src/proxy.ts` solo comprueba que la cookie exista. La API es la que valida el token y los permisos.
- La API no indica qué puede modificar cada persona. `src/lib/api/workspace.ts` lo deduce del rol en el equipo y marca proyectos y tareas con `readOnly`.
- Los errores de la API se convierten en `ApiError`, con el mensaje que recibió el servidor.

## Tiempo real

`RealtimeConnection`, en el layout de las páginas con sesión, mantiene una conexión con `/api/events`. Los avisos solo dicen qué cambió, y cada componente vuelve a pedir lo que muestra con los hooks de `src/hooks/use-realtime.ts`:

| Hook | Uso |
| --- | --- |
| `useRealtimeRefresh` | Actualiza la página cuando llega un aviso que le afecta |
| `useRealtimeReload` | Vuelve a pedir solo los datos de un componente |
| `useRealtimeEvents` | Recibe cada aviso |
| `useRefreshHold` | Aplaza la actualización de la página mientras alguien escribe o arrastra |

- Todo formulario que se pierda o cambie al actualizar la página debe usar `useRefreshHold`.
- Los avisos que llegan juntos se atienden una sola vez, y entre una actualización y otra pasan al menos dos segundos.
- Una pestaña oculta se desconecta a los 30 segundos, o en cuanto otra se conecta, porque el navegador limita las conexiones por sitio. Al volver a ella, se pone al día.
- Si la conexión se corta, reintenta cada vez con más espera, hasta cinco minutos. Mientras tanto, la web funciona sin actualizarse sola.
- Si dos personas editan la misma tarea, se conserva lo último que se guardó. El formulario avisa si la tarea cambió mientras estaba abierto.

## Convenciones

- Lee [AGENTS.md](AGENTS.md) antes de cambiar código: esta versión de Next.js tiene diferencias importantes con las anteriores.
- Los textos de la interfaz van en español.
- Las prioridades se definen en `src/lib/api/tasks.ts`, y sus etiquetas y colores en `src/lib/util/constants.ts`.
- Los nombres y colores de los estatus vienen de la API. `src/lib/api/statuses.ts` reúne las reglas para elegirlos, y `TaskStatusBadge` los muestra.
- Las páginas donde una tarea nueva no empieza vacía incluyen `QuickCreateDefaults`, con el proyecto, la lista o si se asigna a la persona.
- Los atajos de una sola tecla se comprueban con `isPlainShortcut`, que los ignora al escribir o con un panel abierto.
- Los campos personalizados se capturan con `CustomFieldInput` y se muestran con `CustomFieldValueText`. Sus reglas de formato están en `src/lib/util/custom-fields.ts`.

## Licencia

Solo uso personal y no comercial. Consulta [LICENSE.md](../../LICENSE.md).

[Volver al README principal](../../README.md)
