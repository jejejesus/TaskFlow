import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import type { TaskMovePreview } from "@/lib/api/custom-fields";
import { describeFieldValue } from "@/lib/util/custom-fields";

/** Avisa qué campos personalizados se pierden al mover la tarea de proyecto. */
export default function LostFieldsAlert({ fields }: { fields: TaskMovePreview["lostFields"] }) {
  if (fields.length === 0) return null;

  return (
    <Alert role="status">
      <AlertTitle>Al mover la tarea se perderán estos datos</AlertTitle>
      <AlertDescription>
        <ul className="list-disc pl-4">
          {fields.map(({ name, value, subtaskCount }, index) => {
            const subtasks =
              subtaskCount > 0 &&
              `${subtaskCount} ${subtaskCount === 1 ? "subtarea" : "subtareas"}`;
            return (
              <li key={index} className="wrap-anywhere">
                {name}
                {value && `: ${describeFieldValue(value)}`}
                {subtasks && (value ? `, y el de ${subtasks}` : `, en ${subtasks}`)}
              </li>
            );
          })}
        </ul>
        El destino no tiene un campo equivalente para ellos.
      </AlertDescription>
    </Alert>
  );
}
