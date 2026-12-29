"use client";

import { useState } from "react";
import { addLink, removeLink, searchLinkCandidates } from "@/actions/links-actions";
import { changeTaskStatus } from "@/actions/tasks-actions";
import { Checkbox } from "@/components/ui/checkbox";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import type { RelatedTaskResponse } from "@/lib/api/dependencies";
import { linkTypeLabels, TaskLinkType, type TaskLinkResponse } from "@/lib/api/links";
import { TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";
import RelationsSection, { type RelationTexts } from "../relations/relations-section";

const texts: RelationTexts = {
  heading: "Tareas relacionadas",
  empty: "Sin tareas relacionadas",
  loadError: "Error al cargar las tareas relacionadas",
  add: "Vincular tarea",
  added: "Tarea vinculada",
  removeQuestion: "¿Quitar vínculo?",
  removed: "Vínculo quitado",
  removeLabel: "Quitar vínculo con",
};

const types = [TaskLinkType.RelatedTo, TaskLinkType.DuplicateOf, TaskLinkType.DuplicatedBy];

type LinkedTask = Pick<TaskResponse, "id" | "title" | "status">;

/** Tareas relacionadas y duplicadas. Al marcar una duplicada, se puede terminar de una vez. */
export default function LinksSection({
  task,
  readOnly,
  result,
}: {
  task: LinkedTask;
  readOnly: boolean;
  result: ActionResult<TaskLinkResponse[]>;
}) {
  const [finish, setFinish] = useState(false);

  /** La que sobra, si es que falta terminarla. */
  function getOpenDuplicate(type: TaskLinkType, other: RelatedTaskResponse): LinkedTask | null {
    if (type === TaskLinkType.RelatedTo) return null;
    const duplicate = type === TaskLinkType.DuplicateOf ? task : other;
    return duplicate.status === TaskCurrentStatus.Done ? null : duplicate;
  }

  async function handleAdd(type: TaskLinkType, other: RelatedTaskResponse) {
    const added = await addLink(task.id, type, other.id);
    const duplicate = getOpenDuplicate(type, other);
    if (!added.ok || !finish || !duplicate) return added;

    // El vínculo ya se guardó, así que un fallo aquí se avisa aparte.
    const finished = await changeTaskStatus(duplicate.id, String(TaskCurrentStatus.Done)).catch(
      () => null,
    );
    if (!finished?.ok) {
      toast.add({
        title: "No se pudo terminar la duplicada",
        description: finished?.error ?? "No se pudo conectar con el servidor.",
        type: "error",
        priority: "high",
      });
    }
    return added;
  }

  return (
    <RelationsSection
      id="task-links"
      texts={texts}
      types={types}
      labels={linkTypeLabels}
      taskId={task.id}
      readOnly={readOnly}
      result={result}
      searchCandidates={searchLinkCandidates}
      onAdd={handleAdd}
      onRemove={removeLink}
      onOpen={() => setFinish(false)}
      extraFields={(type, other) => {
        const duplicate = getOpenDuplicate(type, other);
        return (
          duplicate && (
            <label className="flex items-start gap-2 text-sm">
              <Checkbox checked={finish} onCheckedChange={setFinish} className="mt-0.5" />
              <span className="min-w-0 wrap-anywhere">
                Pasar «{duplicate.title}» a un estatus terminado
              </span>
            </label>
          )
        );
      }}
    />
  );
}
