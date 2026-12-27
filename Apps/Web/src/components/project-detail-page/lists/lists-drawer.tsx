"use client";

import { useState } from "react";
import { toast } from "@/components/ui/toast";
import {
  Drawer,
  DrawerContent,
  DrawerDescription,
  DrawerHeader,
  DrawerTitle,
} from "@/components/ui/drawer";
import { useIsMobile } from "@/hooks/use-mobile";
import { useOpenKey } from "@/hooks/use-open-key";
import { useRefreshHold } from "@/hooks/use-realtime";
import ListsEditor from "./lists-editor";

/** Drawer para administrar las listas de un proyecto. Cada cambio se guarda al momento. */
export default function ListsDrawer({
  projectId,
  open,
  onOpenChange,
  onChanged,
}: {
  projectId: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onChanged: () => void;
}) {
  const isMobile = useIsMobile();
  const contentKey = useOpenKey(open);
  useRefreshHold(open);
  const [saving, setSaving] = useState(false);

  return (
    <Drawer
      open={open}
      onOpenChange={(next) => {
        if (!saving) onOpenChange(next);
      }}
      swipeDirection={isMobile ? "down" : "right"}
    >
      <DrawerContent>
        <DrawerHeader>
          <DrawerTitle>Administrar listas</DrawerTitle>
          <DrawerDescription>
            Las listas agrupan las tareas del proyecto. Son opcionales: una tarea puede no estar en
            ninguna.
          </DrawerDescription>
        </DrawerHeader>
        <ListsEditor
          key={contentKey}
          projectId={projectId}
          saving={saving}
          onSavingChange={setSaving}
          onChanged={(message) => {
            toast.add({ title: message, type: "success" });
            onChanged();
          }}
        />
      </DrawerContent>
    </Drawer>
  );
}
