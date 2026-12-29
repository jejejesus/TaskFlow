"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { Button } from "@/components/ui/button";

export default function CreateTaskButton() {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);

  return (
    <>
      <Button onClick={() => setFormOpen(true)}>Crear tarea</Button>
      <TaskFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        task={null}
        assignToMe
        onSaved={() => startTransition(() => router.refresh())}
      />
    </>
  );
}
