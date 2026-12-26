import { HugeiconsIcon } from "@hugeicons/react";
import {
  ChartRingIcon,
  CircleCheckIcon,
  Clock01Icon,
  ListChecksIcon,
} from "@hugeicons/core-free-icons";
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import type { ProjectSummaryResponse } from "@/lib/api/projects";

export default function ProjectSummary({ summary }: { summary: ProjectSummaryResponse }) {
  const progress = Math.round(summary.progressPercentage);
  const items = [
    {
      label: "Total de tareas",
      value: summary.totalTasks.toLocaleString("es-MX"),
      icon: ListChecksIcon,
      color: "#CF9FFF",
    },
    {
      label: "Completadas",
      value: summary.completedTasks.toLocaleString("es-MX"),
      icon: CircleCheckIcon,
      color: "#0BDA51",
    },
    {
      label: "Pendientes",
      value: summary.pendingTasks.toLocaleString("es-MX"),
      icon: Clock01Icon,
      color: "#FFBF00",
    },
    { label: "Avance", value: `${progress}%`, icon: ChartRingIcon, color: "#5F9EA0" },
  ];

  return (
    <section aria-label="Resumen del proyecto" className="flex flex-col gap-3 py-4">
      <div className="grid grid-cols-2 gap-4 xl:grid-cols-4">
        {items.map((item) => (
          <Card key={item.label} size="sm">
            <CardHeader>
              <CardDescription>{item.label}</CardDescription>
              <CardTitle className="text-2xl tabular-nums">{item.value}</CardTitle>
              <CardAction>
                <HugeiconsIcon icon={item.icon} strokeWidth={2} color={item.color} />
              </CardAction>
            </CardHeader>
          </Card>
        ))}
      </div>
      <div
        role="progressbar"
        aria-label="Avance del proyecto"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={progress}
        className="h-2 overflow-hidden rounded-full bg-muted"
      >
        <div
          className="h-full rounded-full bg-emerald-500 transition-[width]"
          style={{ width: `${progress}%` }}
        />
      </div>
    </section>
  );
}
