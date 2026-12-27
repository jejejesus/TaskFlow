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
import StatusesEditor from "./statuses-editor";

/** Drawer para configurar los estatus de un proyecto. Cada cambio se guarda al momento. */
export default function StatusesDrawer({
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
          <DrawerTitle>Configurar estatus</DrawerTitle>
          <DrawerDescription>
            Los grupos definen el avance del proyecto. Debe haber al menos un estatus pendiente y
            uno terminado.
          </DrawerDescription>
        </DrawerHeader>
        <StatusesEditor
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
