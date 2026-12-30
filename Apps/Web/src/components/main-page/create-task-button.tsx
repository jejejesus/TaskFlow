"use client";

import { useQuickCreate } from "@/components/quick-create/quick-create-provider";
import { Button } from "@/components/ui/button";

export default function CreateTaskButton() {
  const openForm = useQuickCreate();

  return <Button onClick={openForm}>Crear tarea</Button>;
}
