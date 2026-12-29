"use client";

import type { ReactNode } from "react";
import { Dialog } from "@base-ui/react/dialog";
import { HugeiconsIcon } from "@hugeicons/react";
import { Cancel01Icon } from "@hugeicons/core-free-icons";
import { cn } from "cn";
import { Button } from "@/components/ui/button";
import Image from "next/image";

/** Botón con `children` que abre la imagen en grande. */
export default function ImageViewer({
  src,
  name,
  className,
  actions,
  children,
}: {
  src: string;
  name: string;
  className?: string;
  /** Controles junto al botón de cerrar. */
  actions?: ReactNode;
  children: ReactNode;
}) {
  return (
    <Dialog.Root>
      <Dialog.Trigger
        aria-label={`Ver ${name} en grande`}
        className={cn(
          "cursor-zoom-in rounded-md outline-none focus-visible:ring-2 focus-visible:ring-ring",
          className,
        )}
      >
        {children}
      </Dialog.Trigger>
      <Dialog.Portal>
        <Dialog.Backdrop className="fixed inset-0 z-50 bg-black/80 transition-opacity duration-150 data-ending-style:opacity-0 data-starting-style:opacity-0" />
        <Dialog.Popup className="fixed inset-0 z-50 m-auto flex h-fit max-h-dvh w-fit max-w-full flex-col gap-2 p-3 outline-none">
          <div className="flex min-w-0 items-center gap-2 rounded-md bg-popover px-3 py-1.5 text-popover-foreground">
            <Dialog.Title className="min-w-0 flex-1 truncate text-sm font-medium">
              {name}
            </Dialog.Title>
            {actions}
            <Dialog.Close
              render={<Button variant="ghost" size="icon" aria-label="Cerrar" title="Cerrar" />}
            >
              <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
            </Dialog.Close>
          </div>
          <Image
            src={src}
            alt={name}
            className="mx-auto max-h-[calc(100dvh-5rem)] min-h-0 max-w-full rounded-md bg-popover object-contain"
          />
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
