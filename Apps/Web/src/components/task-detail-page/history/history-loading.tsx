import { Skeleton } from "@/components/ui/skeleton";

export default function HistoryLoading() {
  return (
    <div role="status" aria-label="Cargando historial..." className="flex flex-col gap-3">
      <Skeleton className="h-5 w-24" />
      <Skeleton className="h-10 w-full" />
    </div>
  );
}
