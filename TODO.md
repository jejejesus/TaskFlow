# TaskFlow: hoja de ruta

## Objetivo

Convertir TaskFlow en un rival de la suite **Projects de ClickUp**: un solo lugar donde una persona o un equipo pueda planear, ejecutar y medir su trabajo.

La suite tiene siete módulos. Así está TaskFlow frente a cada uno:

| Módulo de ClickUp | Qué debe resolver en TaskFlow                                                 | Hoy                               | Fase |
| ----------------- | ----------------------------------------------------------------------------- | --------------------------------- | ---- |
| Tasks             | Tareas completas: responsables, subtareas, campos, dependencias y comentarios | Básico                            | 2    |
| Board             | Tablero configurable por proyecto                                             | Básico: columnas por estatus      | 3    |
| Views             | Varias formas de ver las mismas tareas, guardadas y compartidas               | Básico: lista y kanban personales | 3    |
| Sprints           | Planear iteraciones y medir la velocidad                                      | No existe                         | 4    |
| Gantt             | Cronograma con dependencias y ruta crítica                                    | No existe                         | 5    |
| Dashboards        | Paneles configurables con métricas                                            | Básico: resumen fijo en el inicio | 6    |
| Goals             | Metas medibles conectadas con el trabajo                                      | No existe                         | 7    |

### En qué queremos ser mejores

- **Sencillez:** crear un proyecto y su primera tarea en menos de un minuto, sin configurar nada.
- **Rapidez:** las acciones comunes se reflejan al instante y se pueden hacer con el teclado.
- **Español primero:** interfaz, mensajes y documentación en español desde el origen.
- **Control de los datos:** cada persona puede ejecutar TaskFlow en su propio equipo.

## Orden de trabajo

| Fase             | Resultado                                             | Prioridad | Depende de                   |
| ---------------- | ----------------------------------------------------- | --------- | ---------------------------- |
| 1. Base web      | Todo lo que ya hace la API se puede usar desde la web | Crítica   | Nada                         |
| 2. Tasks         | Un equipo puede repartir y seguir trabajo real        | Crítica   | 1                            |
| 3. Board y Views | Cada proyecto se ve y se organiza a su manera         | Alta      | 2                            |
| 4. Sprints       | Un equipo ágil puede planear y cerrar iteraciones     | Alta      | 2 y 3                        |
| 5. Gantt         | Un proyecto con fechas se planea visualmente          | Alta      | 2 y 3                        |
| 6. Dashboards    | El avance se entiende sin abrir cada tarea            | Media     | 2; las tarjetas de sprint, 4 |
| 7. Goals         | Las metas avanzan solas con el trabajo terminado      | Media     | 2                            |
| 8. Plataforma    | Automatizaciones, integraciones y administración      | Baja      | 2 a 7                        |

La fase [Calidad](#calidad-continua) avanza en paralelo con todas.

**Primer lanzamiento (MVP):** fases 1, 2 y 3. Con ellas, un equipo puede gestionar un proyecto compartido de principio a fin.

---

## Fase 1. Base web

La web se reescribió y todavía no cubre lo que la API ya ofrece. Esta fase cierra esa brecha antes de agregar módulos.

### Proyectos

- [x] Página `/projects` con lista, búsqueda y estado vacío.
- [x] Crear, editar y eliminar proyectos, con nombre, descripción, color y equipo.
- [x] Página `/projects/[id]` con resumen, lista y kanban.
- [x] Mostrar los proyectos reales en la barra lateral, en lugar de los de ejemplo.

### Equipos

- [x] Páginas de equipos: crear, editar, eliminar y ver integrantes.
- [x] Invitar por correo, revocar, aceptar y rechazar invitaciones.
- [x] Cambiar roles y quitar integrantes.
- [x] Selector de equipo o espacio personal en la barra lateral.
- [x] Ocultar o deshabilitar las acciones que el rol no permite.
- [x] Vista de auditoría para administradores.

### Cuenta, actividad y notificaciones

- [x] Página de perfil y cambio de contraseña.
- [x] Preferencias de notificaciones por correo.
- [x] Página `/activity` con filtros por equipo, proyecto y tipo.
- [x] Página `/notifications` para leer, marcar y eliminar.
- [x] Contador de no leídas en la campana del encabezado.
- [x] Autocompletar menciones con `@` en el formulario de tareas.

### Correcciones pendientes

- [x] Activar los botones de crear tarea, crear proyecto y recargar del inicio.
- [x] Quitar el estatus "Validada" del filtro, porque la API no lo acepta.
- [x] Mostrar y filtrar por proyecto en la lista de tareas.
- [x] Destacar las tareas vencidas y las próximas a vencer.
- [x] Traducir el menú de proyectos de la barra lateral.
- [x] Dar función a Soporte y Feedback, o retirarlos. Se retiraron por ahora.
- [x] Llamar a `/api/auth/logout` al cerrar sesión.
- [x] Corregir el alias `utils` de `components.json`, que apunta a una ruta inexistente.

**Terminada cuando:** dos personas pueden formar un equipo, compartir un proyecto y trabajar en sus tareas usando solo la web.

---

## Fase 2. Tasks

Es la base de todos los demás módulos: tableros, sprints, Gantt, paneles y metas leen los datos que se definan aquí.

### Organización

- [x] Decidir la [jerarquía](#jerarquía): Equipo, Proyecto, Lista, Tarea, Subtarea.
- [x] Listas opcionales para agrupar las tareas de un proyecto.
- [ ] Clave única por proyecto e identificador legible por tarea, por ejemplo `WEB-42`.
- [ ] Ciclo de vida del proyecto: activo, archivado y cerrado.
- [ ] Responsable del proyecto.

#### Jerarquía

| Nivel | Regla |
| --- | --- |
| Equipo | Opcional. Sin equipo, el proyecto es personal. |
| Proyecto | Define los integrantes y los estatus, que comparten todas sus listas. |
| Lista | Opcional. Pertenece a un solo proyecto y no contiene otras listas. |
| Tarea | Está en una lista o en ninguna. Sin proyecto no puede tener lista. |
| Subtarea | Comparte el proyecto y la lista de su tarea. No contiene otras subtareas. |

### Datos de la tarea

- [x] Uno o varios responsables, aparte de quien creó la tarea.
- [ ] Fecha de inicio, además de la fecha límite.
- [x] Estatus configurables por proyecto, agrupados en pendiente, activo y terminado.
- [ ] Fecha real de inicio y de término, para calcular métricas.
- [ ] Etiquetas.
- [ ] Tipos de tarea: tarea, error, historia, épica e hito.
- [ ] Estimación de tiempo y puntos.
- [ ] Campos personalizados: texto, número, fecha, lista, casilla, persona y enlace.

### Relaciones

- [x] Subtareas con avance calculado.
- [ ] Listas de verificación.
- [ ] Dependencias "bloquea a" y "espera a", sin permitir ciclos.
- [ ] Tareas relacionadas y duplicadas.

### Colaboración

- [x] Comentarios con Markdown, menciones, edición y reacciones.
- [x] Archivos adjuntos.
- [ ] Seguidores de una tarea.
- [ ] Historial de cambios por campo.
- [ ] Notificar asignaciones, comentarios y fechas próximas.
- [ ] Actualizaciones en tiempo real entre integrantes.

### Productividad

- [x] Vista detallada de tarea con su propia dirección para compartir.
- [ ] Sección "Asignadas a mí".
- [ ] Creación rápida desde cualquier página.
- [ ] Edición en línea y acciones masivas.
- [ ] Tareas recurrentes.
- [ ] Plantillas de tareas y proyectos.
- [ ] Registro de tiempo.
- [ ] Papelera con restauración.

**Terminada cuando:** una tarea puede tener responsables, fechas, subtareas, dependencias y comentarios, y sus integrantes se enteran de los cambios.

---

## Fase 3. Board y Views

### Motor de vistas

- [ ] Modelo de vista guardada: tipo, filtros, orden, agrupación y campos visibles.
- [ ] Filtros combinables con "y" y "o" por cualquier campo.
- [ ] Agrupar por estatus, responsable, prioridad, etiqueta o fecha.
- [ ] Vistas privadas, compartidas y protegidas.
- [ ] Vista predeterminada y vistas fijadas por proyecto.
- [ ] Vistas que reúnan tareas de varios proyectos.

### Board

- [ ] Columnas configurables: crear, renombrar, reordenar, dar color y eliminar.
- [ ] Orden manual de las tarjetas dentro de cada columna.
- [ ] Límites de trabajo en curso, con aviso al superarlos.
- [ ] Carriles por responsable, prioridad o épica.
- [ ] Elegir qué campos muestra cada tarjeta.
- [ ] Crear tareas directamente en una columna.
- [ ] Carga gradual para tableros grandes. Hoy se descargan todas las tareas.

### Otros tipos de vista

- [ ] Lista agrupada y con columnas configurables.
- [ ] Calendario con arrastre para cambiar fechas.
- [ ] Tabla con edición tipo hoja de cálculo.
- [ ] Carga de trabajo por integrante.

### Búsqueda

- [ ] Buscador global de tareas, proyectos y personas. El campo del encabezado aún no funciona.
- [ ] Paleta de comandos con `Ctrl + K`.
- [ ] Buscar también en descripciones y comentarios.

**Terminada cuando:** un equipo puede guardar varias vistas de un mismo proyecto y todas muestran los mismos datos.

---

## Fase 4. Sprints

- [ ] Entidad Sprint con nombre, objetivo, fechas y estado.
- [ ] Backlog ordenado por prioridad.
- [ ] Planeación: arrastrar tareas del backlog al sprint.
- [ ] Puntos por tarea y capacidad por integrante.
- [ ] Iniciar y cerrar sprints.
- [ ] Al cerrar, mover lo pendiente al siguiente sprint o al backlog.
- [ ] Tablero del sprint activo.
- [ ] Gráficas burndown y burnup.
- [ ] Velocidad de los últimos sprints.
- [ ] Registro de cambios de alcance durante el sprint.
- [ ] Notas de retrospectiva.
- [ ] Creación automática del siguiente sprint.

**Terminada cuando:** un equipo completa dos sprints seguidos y puede comparar lo comprometido con lo terminado.

---

## Fase 5. Gantt

Requiere fechas de inicio, dependencias e hitos de la fase 2.

- [ ] Cronograma con escala por día, semana, mes y trimestre.
- [ ] Mover y alargar barras para cambiar fechas.
- [ ] Crear dependencias arrastrando entre barras.
- [ ] Reprogramar las tareas dependientes al mover una, con opción de deshacer.
- [ ] Hitos.
- [ ] Ruta crítica y holgura.
- [ ] Avance por tarea y por grupo de subtareas.
- [ ] Línea base para comparar el plan original con el real.
- [ ] Vista de varios proyectos.
- [ ] Exportar a PDF e imagen.

**Terminada cuando:** al mover una tarea se ajustan sus dependientes y se ve de inmediato si cambia la fecha final del proyecto.

---

## Fase 6. Dashboards

- [ ] Endpoints de métricas calculadas en el servidor, con los mismos permisos que las tareas.
- [ ] Paneles personales, de proyecto y de equipo.
- [ ] Tarjetas que se agregan, mueven y redimensionan.
- [ ] Filtros globales por fecha, proyecto y persona.
- [ ] Tarjetas básicas: conteos, tareas vencidas y distribución por estatus, prioridad y responsable.
- [ ] Tarjetas de flujo: tiempo de ciclo, tiempo de entrega y flujo acumulado.
- [ ] Tarjetas de sprint: burndown, burnup y velocidad.
- [ ] Tarjetas de metas y de tiempo registrado.
- [ ] Abrir la lista de tareas detrás de cada dato.
- [ ] Compartir paneles y exportar a CSV y PDF.

**Terminada cuando:** una persona arma un panel útil en pocos minutos y cada cifra se puede rastrear hasta sus tareas.

---

## Fase 7. Goals

- [ ] Metas con responsable, periodo, descripción y equipo.
- [ ] Resultados medibles de tipo numérico, monetario, sí o no, y tareas completadas.
- [ ] Avance automático a partir de tareas, proyectos o sprints vinculados.
- [ ] Avance general de la meta con pesos por resultado.
- [ ] Carpetas por periodo o área.
- [ ] Estado de salud: en curso, en riesgo o atrasada.
- [ ] Historial de avances con comentarios.
- [ ] Metas alineadas entre equipo y persona (OKR).
- [ ] Permisos para ver y editar.

**Terminada cuando:** al completar tareas vinculadas, la meta avanza sin actualizarla a mano.

---

## Fase 8. Plataforma

### Automatizaciones e integraciones

- [ ] Reglas con disparador, condición y acción.
- [ ] Importar desde ClickUp, Jira, Trello y CSV.
- [ ] Exportar proyectos completos.
- [ ] Integración con GitHub y GitLab: ramas, commits y pull requests.
- [ ] Integración con Slack, Microsoft Teams y calendarios.
- [ ] API pública con tokens personales y webhooks.
- [ ] Formularios que crean tareas.

### Seguridad y administración

- [ ] Verificar el correo y recuperar la contraseña.
- [ ] Revocar sesiones al cerrar sesión o cambiar la contraseña.
- [ ] Autenticación de dos factores.
- [ ] Inicio de sesión con Google y otros proveedores.
- [ ] Permisos por proyecto e invitados externos.
- [ ] Administración de la plataforma.

### Más adelante

- [ ] Documentos y pizarras vinculados a tareas.
- [ ] Asistente con IA para resumir, desglosar y buscar trabajo.
- [ ] Aplicación móvil y modo sin conexión.
- [ ] Portafolios de proyectos.

---

## Calidad continua

- [ ] Agregar `tests/Services.UnitTests` a `Services.slnx`; hoy `dotnet test Services.slnx` no ejecuta las pruebas.
- [ ] Pruebas de integración de la API con PostgreSQL.
- [ ] Pruebas de permisos por cada rol y endpoint.
- [ ] Pruebas unitarias y de extremo a extremo para la web.
- [ ] Integración continua: compilar, probar, revisar reglas y formato.
- [ ] Scripts `lint` y `fmt` en `package.json`.
- [ ] Manejo global de errores con respuestas uniformes en la API.
- [ ] Control de ediciones simultáneas para no sobrescribir cambios ajenos.
- [ ] Límite de peticiones, sobre todo en acceso y registro.
- [ ] Registro estructurado y métricas de rendimiento.
- [ ] Docker Compose para levantar base de datos, API y web.
- [ ] Accesibilidad con teclado y lector de pantalla en cada módulo.
- [ ] Diseño adaptable a teléfono y tableta.
- [ ] Revisar índices y consultas con volúmenes grandes de tareas.
- [ ] Respetar la zona horaria de cada persona.

---

## Completado

### API

- [x] Cuentas propias con JWT, contraseñas PBKDF2-SHA256 y bloqueo por intentos fallidos.
- [x] Perfil: consulta, actualización completa y parcial.
- [x] Tareas: CRUD, estatus, prioridad, fecha límite, búsqueda, filtros, orden y paginación.
- [x] Proyectos personales y de equipo, con resumen de avance.
- [x] Equipos con roles Admin, Member y Viewer.
- [x] Invitaciones por correo con vencimiento.
- [x] Directorio de usuarios y menciones en tareas.
- [x] Actividad, notificaciones y preferencias de correo.
- [x] Auditoría por equipo.
- [x] Pruebas unitarias de dominio, aplicación y autenticación.

### Web

- [x] Registro, inicio y cierre de sesión con rutas protegidas.
- [x] Inicio con resumen, tareas recientes y proyectos.
- [x] `/my-tasks` en lista, con búsqueda, filtros, orden y paginación.
- [x] `/my-tasks` en kanban, con arrastre mediante puntero o teclado.
- [x] Crear, editar, duplicar y eliminar tareas, y cambiar su estatus.

---

## Criterios de desarrollo

1. Una función está terminada cuando funciona en la API y en la web, tiene pruebas y respeta los permisos.
2. Los permisos y las validaciones se garantizan en la API. La web solo los refleja.
3. Las reglas de negocio viven en dominio y aplicación, no en los controladores.
4. Todo debe servir para proyectos personales y de equipo.
5. Todas las vistas leen el mismo modelo de tarea. Ningún módulo guarda su propia copia.
6. Cada módulo se publica primero en su versión más simple y útil.
7. TaskFlow se inspira en las capacidades de ClickUp, no copia su marca, textos ni diseño.
8. Este documento se actualiza al completar o cambiar una función.

## Referencias

- [Funciones principales de ClickUp](https://help.clickup.com/hc/en-us/articles/6311563319063-Core-ClickUp-features)
- [Vistas de ClickUp](https://help.clickup.com/hc/en-us/articles/6329880717719-Intro-to-views)
- [Gantt en ClickUp](https://help.clickup.com/hc/en-us/articles/40982447293207-How-to-use-Gantt-charts-for-project-planning)
- [Sprints en ClickUp](https://help.clickup.com/hc/en-us/articles/40976121279639-How-to-set-up-Sprint-planning-for-Agile-teams)
