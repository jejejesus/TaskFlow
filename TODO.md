# TaskFlow — hoja de ruta

> **Objetivo:** pasar de *"My Tasks"* (tareas personales) a una herramienta de **gestión de proyectos al estilo Jira**, con **equipos (teams)**, proyectos compartidos, tablero Kanban/Scrum y permisos. Este archivo lista pendientes (`[ ]`) y lo ya hecho (`[x]`).

> **Nota sobre backend:** hoy `Services` tiene `Users` propia + `Projects` + `Tasks`, **sin roles** (se quitó ASP.NET Identity y sus tablas `AspNet*`). La mayoría de lo contemplado aquí en **Equipos**, **Jira** y **Scrum** **requiere nuevos datos y soporte de API** (membresías, roles, sprints, comentarios, historial, etc.).

---

## 1. Equipos (Teams) — prioridad alta

Base para *"gestionar proyectos incluso en equipos"*. Nueva capa de datos + API.

- [ ] Crear **equipos / espacios de trabajo** (`Teams`): nombre, clave, descripción, avatar, owner.
- [ ] **Membresía**: invitar por correo, aceptar invitación, expulsar, abandonar; distinguir miembros vs. invitados; **proyectos por equipo**.
- [ ] **Roles y permisos** por equipo: `Admin`, `Member`, `Viewer` (o granular: crear/editar/mover/borrar issues, gestionar proyecto, administrar equipo, ver todo). Reintroducir roles que se han quitado del backend; verificar permisos en cada endpoint.
- [ ] Asignación de usuarios a equipos/proyectos y **proyectos compartidos entre equipos**.
- [ ] **@menciones** a miembros, directorio de equipo, búsqueda de personas.
- [ ] **Feed de actividad / notificaciones** del equipo (quién creó/movió/comentó/asignó), preferencias por usuario, campana in-app, correo.
- [ ] **Audit log** de cambios en issues/proyectos/equipo (quién, qué, cuándo; historial de estados).

## 2. Proyectos al estilo Jira

- [ ] **Clave de proyecto** (p. ej. `TASK`, `WEB`) y **identificador de issue legible** `CLAVE-123`; numeración automática por proyecto.
- [ ] **Plantillas de proyecto** (Kanban, Scrum, simple) y tipos de proyecto; configuración por proyecto.
- [ ] **Roadmap / Epics**: agrupar issues en épicas y ver cronología; **versiones / releases** y *fix version*; **componentes**.
- [ ] **Backlog** vs. tablero activo; grooming; priorización arrastrando; **etiquetar** por épica/versión/componente.
- [ ] **Ciclo de vida del proyecto** (archivar, cerrar, borrar con confirmación); lead del proyecto; metadatos (owner, fechas, descripción, enlace).

## 3. Issues / Tareas (modelo Jira)

- [ ] **Tipos de issue**: `Task`, `Bug`, `Story`, `Epic`, `Subtask` (y custom); iconos; convertir tipo.
- [ ] **Estados y transiciones configurables** (`To Do`, `In Progress`, `In Review`, `Done`, `Blocked`, custom) y **flujos de trabajo** (workflow) por proyecto; no solo `Todo/InProgress/Done`.
- [ ] **Campos**: `assignee`, `reporter`, `priority`, `labels`, `components`, `dueDate`, `storyPoints`, `estimate`, `sprint`, `epic`, `acceptanceCriteria`, `environment`, `fixVersion`, `severity`, `resolution`.
- [ ] **Colaboración**: comentarios (Markdown), editar/borrar, `@menciones`, reacciones, **watchers**, **adjuntos** (imágenes/ficheros), historial del issue (todos los cambios), copiar/clonar, mover entre proyectos.
- [ ] **Issue links**: bloquea / bloqueado por, relacionado, duplica, etc.
- [ ] **Subtasks / checklists con progreso** por tarea; progreso de épica agregado. *(antes "Add subtasks or checklists"; requiere nuevos datos y API)*
- [ ] **Labels** y filtrado por labels. *(antes "Add labels and label-based filtering"; requiere nuevos datos y API)*
- [ ] **Recurrencia / reminders**: tareas recurrentes y recordatorios de vencimiento; infraestructura de scheduling/notificaciones. *(antes "Support recurring tasks and due-date reminders")*
- [ ] **Búsqueda avanzada**: lenguaje de consulta **JQL-like**, **vistas guardadas / filtros compartidos**, filtros rápidos.
- [ ] **Campos personalizados** (custom fields) por proyecto.
- [ ] **Plantillas de issue**; crear rápido (`C`), atajos de teclado Jira.

## 4. Tablero Kanban y Scrum

**Kanban (conservar lo actual + elevarlo a Jira):**
- [ ] **Columnas configurables** por proyecto; **swimlanes**; **WIP limits**; mapeo estado↔columna; políticas de columna.
- [ ] Ofrecer **duplicar y eliminar** en tarjetas Kanban con la misma confirmación y manejo de errores que la lista. *(conservar)*
- [ ] Mejorar rendimiento Kanban para colecciones grandes sin perder todas las tareas y sin controles de filtro/paginación. *(conservar)*
- [ ] Verificar anuncios de lector de pantalla y **teclado** para mover tarjetas; comportamiento responsive en pantallas estrechas. *(conservar)*

**Scrum / Sprints (nuevo):**
- [ ] **Sprints**: crear, iniciar, cerrar; **sprint backlog**; `sprint goal`; capacidad; **burndown/burnup**, velocidad; carry-over al siguiente sprint.
- [ ] **Planning** y retro; reportes de sprint; estadísticas de equipo.

## 5. Reportes y dashboards

- [ ] Tablero personal y de equipo; **filtros JQL-like**; **cumulative flow**, **control chart**, distribución por estado/assignee/priority/tipo; métricas de ciclo/lead time; exportación.
- [ ] **Dashboards** configurables con widgets; **"My issues"**, **"Watched"**, **"Assigned to me"**.

---

## Conservar / mejorar (existente, orientado a "My Tasks")

### Usabilidad y rendimiento

- [ ] Mostrar el proyecto en la lista y añadir **filtro por proyecto**; extender la API con query. *(base; ver también JQL-like en §3)*
- [ ] Resaltar fechas **vencidas y próximas**, considerando la zona horaria local del usuario.
- [ ] Forma explícita de **limpiar la fecha de vencimiento** en el formulario.
- [ ] Verificar anuncios de teclado/lector de pantalla para movimientos; revisar responsive en pantallas estrechas. *(ya listado en Kanban; mantener para lista)*

---

## Completado (base actual)

### Tareas, lista y Kanban
- [x] Selector de proyecto en el formulario para asignar, mover o quitar proyecto al crear/editar.
- [x] Distinguir lista vacía de resultado vacío por filtros, con acciones para crear tarea o limpiar filtros.
- [x] Acción de **reintento** si falla la carga sin perder vista ni filtros.
- [x] Corregir tooltip de dirección de orden en la lista.
- [x] Cobertura e2e de filtros, paginación, drag/teclado Kanban, actualizaciones fallidas y sesiones expiradas.

### Usuarios / backend (Services)
- [x] Quitar **ASP.NET Core Identity** (tablas `AspNet*`, roles, claims); **entidad `Users` propia** con value objects (`Email`, `UserFullName`, `PhoneNumber`, `ProfilePhotoUrl`, `Password`), hashing **PBKDF2-SHA256** propio, **JWT**; migración limpia `InitialCreate`.
- [x] **Editar perfil** backend `PUT` + `PATCH /api/users/{me|id}`: foto de perfil, correo, número, contraseña, nombre, etc.; verificación `currentPassword`.
- [x] Frontend `/profile` por **secciones con tabs** (Datos personales / Acceso / Seguridad), shadcn, **toasts**, sin mensajes inline.
- [x] **Proyecto de pruebas unitarias xUnit** (`tests/Services.UnitTests`, carpeta de solución `tests`), 141 pruebas.

---

## Ideas futuras (más allá de Jira)

- [ ] **Automatizaciones / reglas** (triggers + acciones: al mover a `Done`, asignar, notificar, crear issue; slas/escalation).
- [ ] **Integraciones**: GitHub/GitLab (PR↔issue, smart commits, branches), Slack/Teams, calendario, import/export CSV; **API/webhooks** pública; plugins.
- [ ] **Time tracking** / estimaciones vs. real; roadmap ejecutivo; **OKRs**; portfolio de proyectos.
- [ ] **Roles de cuenta** globales (site admin), SSO/SCIM, 2FA, auditoría de seguridad; **multi-tenant**.
