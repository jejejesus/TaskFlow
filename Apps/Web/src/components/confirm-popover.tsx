"use client";

import { useState, type ComponentProps, type ReactNode, type RefObject } from "react";
import { Button } from "@/components/ui/button";
import {
  Popover,
  PopoverContent,
  PopoverDescription,
  PopoverHeader,
  PopoverTitle,
} from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import { useOpenKey } from "@/hooks/use-open-key";
import type { ActionResult } from "@/lib/api/action-result";

type ConfirmFormProps = {
  title: string;
  description: ReactNode;
  /** Datos que hacen falta para confirmar. */
  children?: ReactNode;
  confirmLabel: string;
  confirmDisabled?: boolean;
  variant?: ComponentProps<typeof Button>["variant"];
  onConfirm: () => Promise<ActionResult<unknown>>;
  /** Se llama cuando la acción terminó bien, después de cerrar. */
  onConfirmed: () => void;
};

/** Confirma una acción junto a `anchor`. Si la API la rechaza, muestra el motivo y sigue abierto. */
export default function ConfirmPopover({
  open,
  onOpenChange,
  anchor,
  side,
  align = "end",
  ...form
}: ConfirmFormProps & {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  anchor: RefObject<HTMLElement | null>;
} & Pick<ComponentProps<typeof PopoverContent>, "side" | "align">) {
  const formKey = useOpenKey(open);
  const [pending, setPending] = useState(false);

  return (
    <Popover
      open={open}
      onOpenChange={(next) => {
        if (!pending) onOpenChange(next);
      }}
    >
      <PopoverContent anchor={anchor} finalFocus={anchor} side={side} align={align}>
        <ConfirmForm
          key={formKey}
          {...form}
          pending={pending}
          onPendingChange={setPending}
          onClose={() => onOpenChange(false)}
        />
      </PopoverContent>
    </Popover>
  );
}

function ConfirmForm({
  title,
  description,
  children,
  confirmLabel,
  confirmDisabled = false,
  variant = "destructive",
  onConfirm,
  onConfirmed,
  pending,
  onPendingChange,
  onClose,
}: ConfirmFormProps & {
  pending: boolean;
  onPendingChange: (pending: boolean) => void;
  onClose: () => void;
}) {
  const [error, setError] = useState<string | null>(null);

  async function handleConfirm() {
    if (pending) return;
    onPendingChange(true);
    setError(null);
    try {
      const result = await onConfirm();
      if (!result.ok) {
        setError(result.error);
        return;
      }
      onClose();
      onConfirmed();
    } catch {
      setError("No se pudo conectar con el servidor.");
    } finally {
      onPendingChange(false);
    }
  }

  return (
    <>
      <PopoverHeader>
        <PopoverTitle>{title}</PopoverTitle>
        <PopoverDescription className="wrap-anywhere">{description}</PopoverDescription>
      </PopoverHeader>
      {children}
      {error && (
        <p role="alert" className="text-destructive">
          {error}
        </p>
      )}
      <div className="flex justify-end gap-2">
        <Button variant="outline" disabled={pending} onClick={onClose}>
          Cancelar
        </Button>
        <Button
          variant={variant}
          disabled={pending || confirmDisabled}
          onClick={() => void handleConfirm()}
        >
          {pending && <Spinner />}
          {confirmLabel}
        </Button>
      </div>
    </>
  );
}
