"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import { Button } from "@/components/ui/button";

export default function CreateProjectButton() {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);

  return (
    <>
      <Button onClick={() => setFormOpen(true)}>Crear proyecto</Button>
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={null}
        onSaved={() => startTransition(() => router.refresh())}
      />
    </>
  );
}
