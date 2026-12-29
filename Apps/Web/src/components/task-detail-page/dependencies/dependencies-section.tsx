"use client";

import {
  addDependency,
  removeDependency,
  searchDependencyCandidates,
} from "@/actions/dependencies-actions";
import type { ActionResult } from "@/lib/api/action-result";
import {
  dependencyTypeLabels,
  TaskDependencyType,
  type TaskDependencyResponse,
} from "@/lib/api/dependencies";
import RelationsSection, { type RelationTexts } from "../relations/relations-section";

const texts: RelationTexts = {
  heading: "Dependencias",
  empty: "Sin dependencias",
  loadError: "Error al cargar las dependencias",
  add: "Agregar dependencia",
  added: "Dependencia agregada",
  removeQuestion: "¿Quitar dependencia?",
  removed: "Dependencia quitada",
  removeLabel: "Quitar dependencia con",
};

const types = [TaskDependencyType.WaitsFor, TaskDependencyType.Blocks];

/** Tareas a las que espera y tareas que bloquea. */
export default function DependenciesSection({
  taskId,
  readOnly,
  result,
}: {
  taskId: string;
  readOnly: boolean;
  result: ActionResult<TaskDependencyResponse[]>;
}) {
  return (
    <RelationsSection
      id="task-dependencies"
      texts={texts}
      types={types}
      labels={dependencyTypeLabels}
      taskId={taskId}
      readOnly={readOnly}
      result={result}
      searchCandidates={searchDependencyCandidates}
      onAdd={(type, other) => addDependency(taskId, type, other.id)}
      onRemove={removeDependency}
    />
  );
}
