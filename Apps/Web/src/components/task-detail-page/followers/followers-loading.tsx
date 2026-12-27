import { Skeleton } from "@/components/ui/skeleton";
import TaskProperty from "../task-property";

export default function FollowersLoading() {
  return (
    <TaskProperty label="Seguidores">
      <Skeleton role="status" aria-label="Cargando seguidores..." className="h-7 w-32" />
    </TaskProperty>
  );
}
