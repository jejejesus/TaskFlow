import { Skeleton } from "@/components/ui/skeleton";

export default function RelationsLoading({ label }: { label: string }) {
  return (
    <div role="status" aria-label={label} className="flex flex-col gap-2">
      <Skeleton className="h-5 w-32" />
      <Skeleton className="h-10 w-full" />
    </div>
  );
}
