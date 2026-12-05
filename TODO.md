# TaskFlow - Roadmap & TODO

## 🎯 Objetivo del proyecto

Evolucionar TaskFlow de una aplicación de gestión de tareas personales (_My Tasks_) a una plataforma colaborativa de gestión de proyectos inspirada en herramientas como Jira.

El objetivo es ofrecer funcionalidades para trabajar individualmente o en equipo, administrar proyectos compartidos, organizar tareas mediante tableros Kanban y Scrum, y facilitar la colaboración entre sus integrantes.

---

## 📌 Estado general

| Fase | Descripción                       | Prioridad | Estado      |
| ---- | --------------------------------- | --------- | ----------- |
| 1    | Fundamentos de equipos y permisos | Crítica   | Completada  |
| 2    | Colaboración y comunicación       | Alta      | Pendiente   |
| 3    | Gestión de proyectos              | Alta      | Pendiente   |
| 4    | Modelo de Issues y workflows      | Alta      | Pendiente   |
| 5    | Colaboración en Issues            | Media     | Pendiente   |
| 6    | Kanban avanzado                   | Alta      | Pendiente   |
| 7    | Scrum                             | Media     | Pendiente   |
| 8    | Búsqueda y organización           | Media     | Pendiente   |
| 9    | Reportes y dashboards             | Media     | Pendiente   |
| 10   | Mejoras generales de UX           | Media     | En progreso |
| 11   | Funcionalidades futuras           | Baja      | Planeado    |

---

# 🚀 Roadmap

## Fase 1. Fundamentos: Teams, Memberships y permisos

**Prioridad:** Crítica

Establecer la arquitectura necesaria para soportar equipos, proyectos compartidos y autorización.

### Backend - Services

- [x] Diseñar el modelo de dominio para Teams.
- [x] Implementar entidad `Team`.
- [x] Implementar entidad `TeamMembership`.
- [x] Implementar sistema de invitaciones a equipos.
- [x] Implementar estados de invitación: Pending, Accepted, Rejected y Expired.
- [x] Implementar membresías y administración de integrantes.
- [x] Implementar roles por equipo:
  - [x] Admin
  - [x] Member
  - [x] Viewer
- [x] Implementar autorización basada en membresías y permisos.
- [x] Implementar asignación de usuarios a equipos.
- [x] Implementar asignación de usuarios a proyectos.
- [x] Permitir que un proyecto pueda estar asociado a un equipo.
- [x] Mantener compatibilidad con proyectos personales.
- [x] Implementar aislamiento de datos entre equipos.
- [x] Crear pruebas unitarias para permisos y membresías.

### Frontend - Web

- [x] Crear sección de equipos.
- [x] Crear formulario para crear equipos.
- [x] Implementar selector de equipo/workspace.
- [x] Crear página de configuración del equipo.
- [x] Crear vista de integrantes.
- [x] Implementar invitaciones.
- [x] Mostrar roles y permisos de integrantes.
- [x] Implementar administración de miembros.
- [x] Integrar equipos con el selector de proyectos.

---

## Fase 2. Colaboración y comunicación

**Prioridad:** Alta

Agregar funcionalidades que permitan la colaboración entre integrantes de un equipo.

### Backend - Services

- [x] Implementar directorio de usuarios.
- [x] Implementar búsqueda de usuarios.
- [x] Implementar sistema de menciones (@usuario).
- [x] Implementar feed de actividad.
- [x] Implementar registro de eventos de actividad.
- [x] Implementar sistema de notificaciones.
- [x] Implementar preferencias de notificaciones.
- [x] Implementar notificaciones por correo electrónico.
- [x] Implementar registro de auditoría (Audit Log).

### Frontend - Web

- [ ] Crear vista de actividad reciente.
- [ ] Implementar notificaciones dentro de la aplicación.
- [ ] Crear centro de notificaciones.
- [ ] Implementar indicador de notificaciones pendientes.
- [ ] Implementar menciones de usuarios.
- [ ] Crear configuración de preferencias de notificaciones.

---

## Fase 3. Gestión de proyectos

**Prioridad:** Alta

Convertir los proyectos actuales en espacios de trabajo configurables, similares a los proyectos de Jira.

### Backend - Services

- [ ] Implementar clave única de proyecto (Project Key).
- [ ] Implementar identificadores secuenciales para Issues.
- [ ] Generar claves de Issue automáticamente (ej. `TASK-123`).
- [ ] Implementar ciclo de vida de proyectos:
  - [ ] Active
  - [ ] Archived
  - [ ] Closed
  - [ ] Deleted
- [ ] Implementar asignación de Project Lead.
- [ ] Agregar metadatos de proyecto.
- [ ] Implementar plantillas de proyectos:
  - [ ] Kanban
  - [ ] Scrum
  - [ ] Simple Task Management
- [ ] Implementar configuración de proyectos.
- [ ] Implementar componentes de proyecto.
- [ ] Implementar versiones y releases.

### Frontend - Web

- [ ] Crear formulario de creación de proyectos.
- [ ] Permitir seleccionar una plantilla.
- [ ] Mostrar Project Key.
- [ ] Crear página de configuración del proyecto.
- [ ] Implementar administración de componentes.
- [ ] Implementar administración de versiones y releases.
- [ ] Implementar opciones para archivar y cerrar proyectos.

---

## Fase 4. Modelo de Issues y workflows

**Prioridad:** Alta

Evolucionar el modelo actual de tareas hacia un sistema flexible de Issues.

### Backend - Services

- [ ] Definir tipos de Issues:
  - [ ] Task
  - [ ] Bug
  - [ ] Story
  - [ ] Epic
  - [ ] Subtask
- [ ] Implementar estados configurables.
- [ ] Implementar transiciones entre estados.
- [ ] Implementar workflows configurables.
- [ ] Implementar campos adicionales:
  - [ ] Assignee
  - [ ] Reporter
  - [ ] Priority
  - [ ] Labels
  - [ ] Components
  - [ ] Due Date
  - [ ] Story Points
  - [ ] Original Estimate
  - [ ] Remaining Estimate
  - [ ] Sprint
  - [ ] Epic
  - [ ] Acceptance Criteria
  - [ ] Environment
  - [ ] Fix Version
  - [ ] Severity
  - [ ] Resolution
- [ ] Implementar relación entre Issues y Epics.
- [ ] Implementar subtareas.
- [ ] Implementar relaciones entre Issues.
- [ ] Implementar checklists.
- [ ] Implementar seguimiento del progreso de subtareas.

### Frontend - Web

- [ ] Rediseñar formulario de creación de tareas como Issue.
- [ ] Implementar selector de tipo de Issue.
- [ ] Implementar selector de prioridad.
- [ ] Implementar asignación de usuarios.
- [ ] Implementar selector de etiquetas.
- [ ] Implementar campos adicionales según tipo de Issue.
- [ ] Crear vista detallada de Issue.
- [ ] Mostrar relaciones entre Issues.
- [ ] Mostrar progreso de subtareas.

---

## Fase 5. Colaboración en Issues

**Prioridad:** Media

Facilitar la comunicación y el seguimiento de trabajo dentro de cada Issue.

### Backend - Services

- [ ] Implementar comentarios en Issues.
- [ ] Implementar edición y eliminación de comentarios.
- [ ] Soportar Markdown en comentarios.
- [ ] Implementar menciones en comentarios.
- [ ] Implementar reacciones a comentarios.
- [ ] Implementar watchers (usuarios que siguen un Issue).
- [ ] Implementar adjuntos.
- [ ] Implementar historial de cambios.
- [ ] Implementar clonación de Issues.
- [ ] Implementar movimiento de Issues entre proyectos.
- [ ] Implementar enlaces entre Issues.

### Frontend - Web

- [ ] Crear sección de comentarios.
- [ ] Implementar editor Markdown.
- [ ] Implementar menciones en comentarios.
- [ ] Mostrar historial de cambios.
- [ ] Implementar sistema de reacciones.
- [ ] Implementar seguimiento de Issues.
- [ ] Implementar carga y visualización de adjuntos.
- [ ] Implementar opciones para clonar y mover Issues.

---

## Fase 6. Kanban avanzado

**Prioridad:** Alta

Mejorar el tablero Kanban para permitir una administración flexible del flujo de trabajo.

### Backend - Services

- [ ] Implementar columnas configurables.
- [ ] Implementar relación entre columnas y estados.
- [ ] Implementar límites WIP (Work In Progress).
- [ ] Implementar políticas de transición.
- [ ] Implementar configuración de swimlanes.

### Frontend - Web

- [ ] Permitir crear columnas.
- [ ] Permitir editar y eliminar columnas.
- [ ] Permitir reordenar columnas.
- [ ] Implementar swimlanes.
- [ ] Mostrar límites WIP.
- [ ] Implementar indicadores de límites excedidos.
- [ ] Permitir duplicar tarjetas.
- [ ] Permitir eliminar tarjetas con confirmación.
- [ ] Mejorar rendimiento con grandes colecciones de tarjetas.
- [ ] Mejorar navegación mediante teclado.
- [ ] Mejorar accesibilidad para lectores de pantalla.
- [ ] Mejorar experiencia responsive.

---

## Fase 7. Scrum

**Prioridad:** Media

Agregar herramientas para gestionar proyectos mediante metodología Scrum.

### Backend - Services

- [ ] Implementar entidad Sprint.
- [ ] Implementar creación de Sprints.
- [ ] Implementar inicio y cierre de Sprints.
- [ ] Implementar Sprint Goal.
- [ ] Implementar capacidad del Sprint.
- [ ] Implementar asignación de Issues a Sprints.
- [ ] Implementar transferencia de Issues pendientes (Carry Over).
- [ ] Implementar métricas de Sprint.
- [ ] Implementar cálculo de velocidad del equipo.
- [ ] Implementar datos para Burndown y Burnup.

### Frontend - Web

- [ ] Crear vista de Backlog.
- [ ] Implementar planificación de Sprints.
- [ ] Implementar administración de Sprints.
- [ ] Mostrar Sprint Goal.
- [ ] Mostrar capacidad del equipo.
- [ ] Implementar Sprint Board.
- [ ] Crear gráfica Burndown.
- [ ] Crear gráfica Burnup.
- [ ] Crear reporte de velocidad.
- [ ] Implementar vistas para Sprint Planning.
- [ ] Implementar retrospectivas.

---

## Fase 8. Búsqueda y organización

**Prioridad:** Media

Facilitar la búsqueda y organización de proyectos e Issues.

### Backend - Services

- [ ] Implementar búsqueda avanzada de Issues.
- [ ] Diseñar lenguaje de consultas tipo JQL.
- [ ] Implementar filtros personalizados.
- [ ] Implementar vistas guardadas.
- [ ] Implementar filtros compartidos.
- [ ] Implementar backlog independiente del tablero activo.
- [ ] Implementar priorización de backlog.
- [ ] Implementar grooming.
- [ ] Implementar Roadmap.
- [ ] Implementar Epics.
- [ ] Implementar Custom Fields.
- [ ] Implementar plantillas de Issues.

### Frontend - Web

- [ ] Crear buscador global.
- [ ] Implementar filtros avanzados.
- [ ] Crear constructor visual de filtros.
- [ ] Implementar vistas guardadas.
- [ ] Implementar vistas compartidas.
- [ ] Crear vista de Roadmap.
- [ ] Crear administración de Epics.
- [ ] Crear administración de Custom Fields.
- [ ] Implementar plantillas de Issues.

---

## Fase 9. Reportes y dashboards

**Prioridad:** Media

Proporcionar información sobre el progreso y rendimiento de los proyectos y equipos.

### Backend - Services

- [ ] Implementar endpoints para métricas de proyectos.
- [ ] Implementar métricas de productividad.
- [ ] Implementar métricas de Sprints.
- [ ] Implementar Cycle Time.
- [ ] Implementar Lead Time.
- [ ] Implementar datos para Cumulative Flow Diagram.
- [ ] Implementar datos para Control Chart.
- [ ] Implementar exportación de reportes.

### Frontend - Web

- [ ] Crear dashboard personal.
- [ ] Crear dashboard de equipo.
- [ ] Implementar widgets configurables.
- [ ] Implementar gráfica de Issues por estado.
- [ ] Implementar gráfica de Issues por prioridad.
- [ ] Implementar gráfica de Issues por integrante.
- [ ] Implementar Cumulative Flow Diagram.
- [ ] Implementar Control Chart.
- [ ] Implementar reportes de Cycle Time y Lead Time.
- [ ] Implementar exportación de reportes.
- [ ] Crear sección "My Issues".
- [ ] Crear sección "Assigned to Me".
- [ ] Crear sección "Watched Issues".

---

## Fase 10. Mejoras generales de UX y calidad

**Prioridad:** Media

Mejorar funcionalidades existentes, experiencia de usuario, accesibilidad y estabilidad.

### Frontend - Web

- [ ] Mostrar el proyecto asociado en la lista de tareas.
- [ ] Implementar filtro por proyecto.
- [ ] Permitir filtrar tareas mediante parámetros de la API.
- [ ] Mejorar visualización de fechas vencidas.
- [ ] Mejorar visualización de fechas próximas a vencer.
- [ ] Manejar correctamente zonas horarias locales.
- [ ] Permitir limpiar la fecha de vencimiento.
- [ ] Mejorar navegación mediante teclado.
- [ ] Mejorar accesibilidad para lectores de pantalla.
- [ ] Mejorar diseño responsive.
- [ ] Revisar estados de carga y errores.
- [ ] Estandarizar mensajes de error.
- [ ] Mejorar feedback visual de las acciones del usuario.

### Backend - Services

- [ ] Revisar validaciones de entrada.
- [ ] Revisar manejo global de excepciones.
- [ ] Mejorar consistencia de respuestas HTTP.
- [ ] Revisar paginación y rendimiento de consultas.
- [ ] Revisar índices de base de datos.
- [ ] Ampliar cobertura de pruebas unitarias.
- [ ] Agregar pruebas de integración.
- [ ] Agregar pruebas de autorización.
- [ ] Documentar endpoints mediante OpenAPI.

### Calidad y mantenimiento

- [ ] Configurar pipeline CI/CD.
- [ ] Implementar análisis estático de código.
- [ ] Revisar dependencias y vulnerabilidades.
- [ ] Configurar logging estructurado.
- [ ] Implementar monitoreo y observabilidad.

---

# 💡 Funcionalidades futuras

Estas funcionalidades no forman parte del alcance inicial de la plataforma colaborativa. Se considerarán después de completar las fases principales.

## Automatizaciones

- [ ] Implementar motor de automatizaciones.
- [ ] Permitir crear reglas basadas en eventos.
- [ ] Implementar acciones automáticas.
- [ ] Permitir automatizaciones por proyecto.
- [ ] Permitir automatizaciones por equipo.

## Integraciones

- [ ] Integración con GitHub.
- [ ] Integración con GitLab.
- [ ] Integración con Slack.
- [ ] Integración con Microsoft Teams.
- [ ] Integración con calendarios externos.
- [ ] Implementar importación y exportación de proyectos.
- [ ] Implementar API pública.
- [ ] Implementar Webhooks.
- [ ] Diseñar sistema de plugins.

## Gestión avanzada

- [ ] Implementar Time Tracking.
- [ ] Implementar registro de horas por Issue.
- [ ] Implementar Roadmap ejecutivo.
- [ ] Implementar gestión de OKRs.
- [ ] Implementar gestión de portafolios de proyectos.

## Seguridad y administración

- [ ] Implementar roles globales.
- [ ] Implementar administración de plataforma (Site Admin).
- [ ] Implementar Single Sign-On (SSO).
- [ ] Implementar SCIM.
- [ ] Implementar autenticación de dos factores (2FA).
- [ ] Ampliar auditoría de seguridad.
- [ ] Evaluar arquitectura multi-tenant.

---

# ✅ Completado

## Backend - Services

- [x] Eliminar ASP.NET Identity.
- [x] Eliminar tablas y dependencias `AspNet*`.
- [x] Implementar entidad propia de Users.
- [x] Implementar Value Objects.
- [x] Implementar almacenamiento seguro de contraseñas mediante PBKDF2-SHA256.
- [x] Implementar autenticación mediante JWT.
- [x] Implementar endpoint PUT/PATCH para actualizar el perfil.
- [x] Configurar proyecto de pruebas unitarias `tests/Services.UnitTests`.
- [x] Implementar pruebas unitarias para los componentes existentes.

## Frontend - Web

- [x] Implementar selector de proyecto en formulario de tareas.
- [x] Diferenciar estados vacíos de estados sin resultados.
- [x] Implementar retry en operaciones compatibles.
- [x] Implementar tooltip para opciones de ordenamiento.
- [x] Implementar pruebas E2E para filtros.
- [x] Implementar pruebas E2E para paginación.
- [x] Implementar pruebas E2E para drag and drop de Kanban.
- [x] Implementar pruebas E2E para navegación por teclado.
- [x] Implementar pruebas E2E para manejo de errores.
- [x] Implementar pruebas E2E para sesión expirada.
- [x] Crear sección `/profile`.
- [x] Implementar tabs en perfil de usuario.

## Testing

- [x] Configurar xUnit.
- [x] Crear suite de pruebas unitarias para Services.
- [x] Alcanzar 141 pruebas unitarias implementadas.

---

# 🧭 Criterios de desarrollo

Para mantener una arquitectura consistente durante la evolución de TaskFlow:

1. Mantener separación de responsabilidades entre capas.
2. Mantener la lógica de negocio dentro del dominio y la aplicación, evitando trasladarla a los controladores.
3. Mantener autorización y validación en el backend; el frontend no debe ser responsable de garantizar permisos.
4. Diseñar las funcionalidades para soportar tanto proyectos personales como colaborativos.
5. Priorizar pruebas unitarias y de integración para funcionalidades críticas.
6. Evitar dependencias innecesarias entre módulos.
7. Mantener consistencia en contratos y respuestas de la API.
8. Considerar accesibilidad y responsive desde el diseño de cada funcionalidad.
9. Documentar decisiones arquitectónicas importantes.
10. Actualizar este documento conforme se completen o redefinan funcionalidades.

---

# 🏁 Primer objetivo: MVP colaborativo

Antes de implementar todas las funcionalidades de Jira, el primer objetivo funcional debe ser completar este flujo:

1. Un usuario crea un equipo.
2. El administrador invita a otros usuarios.
3. Los usuarios aceptan la invitación.
4. El administrador asigna roles.
5. El equipo crea un proyecto compartido.
6. Los integrantes crean y asignan tareas.
7. Los integrantes pueden consultar la actividad del proyecto.
8. El sistema valida los permisos de cada integrante.

**Criterio de finalización:** un equipo debe poder gestionar un proyecto compartido de principio a fin, con control de acceso y sin afectar los proyectos personales existentes.
