import { Skeleton } from "@/components/ui/skeleton";

export default function AttachmentsLoading() {
  return (
    <div role="status" aria-label="Cargando archivos..." className="flex flex-col gap-2">
      <Skeleton className="h-5 w-24" />
      <Skeleton className="h-14 w-full" />
    </div>
  );
}
