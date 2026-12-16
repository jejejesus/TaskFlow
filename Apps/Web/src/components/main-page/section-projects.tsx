import Link from "next/link";
import { ProjectResponse } from "@/lib/api/projects";

export default function Projects({
  projects,
  loading = false,
}: {
  projects: ProjectResponse[];
  loading?: boolean;
}) {
  return (
    <section className="p-3">
      <div className="pb-3">
        <Link className="font-semibold hover:text-primary hover:underline" href="/projects">
          Proyectos
        </Link>
      </div>
      <ul className="space-y-4">
        {projects.slice(0, 5).map((project) => (
          <li key={project.id} className="flex items-start gap-3">
            <span
              className="mt-1 size-3 shrink-0 rounded-sm"
              style={{ backgroundColor: project.color || "#6366F1" }}
            />
            <div className="min-w-0">
              <Link
                className="truncate font-medium hover:underline"
                href={`/projects/${project.id}?view=kanban`}
              >
                {project.name}
              </Link>
              <p className="truncate text-sm text-muted-foreground">
                {project.description || "Sin descripción"}
              </p>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}
