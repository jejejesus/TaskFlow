import { Skeleton } from "@/components/ui/skeleton";

export default function CommentsLoading() {
  return (
    <div role="status" aria-label="Cargando comentarios..." className="flex flex-col gap-3">
      <Skeleton className="h-5 w-32" />
      <Skeleton className="h-20 w-full" />
      <Skeleton className="h-20 w-full" />
    </div>
  );
}
