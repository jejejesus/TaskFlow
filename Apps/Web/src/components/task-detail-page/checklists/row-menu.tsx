import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  ArrowDown01Icon,
  ArrowUp01Icon,
  Delete02Icon,
  Edit03Icon,
  MoreVerticalIcon,
} from "@hugeicons/core-free-icons";
import ConfirmPopover from "@/components/confirm-popover";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import type { ActionResult } from "@/lib/api/action-result";

/** Menú de una lista de verificación o de uno de sus elementos. */
export default function RowMenu({
  name,
  editLabel,
  isFirst,
  isLast,
  onEdit,
  onMove,
  deleteTitle,
  deleteDescription,
  onDelete,
  onDeleted,
}: {
  name: string;
  editLabel: string;
  isFirst: boolean;
  isLast: boolean;
  onEdit: () => void;
  onMove: (step: 1 | -1) => void;
  deleteTitle: string;
  deleteDescription: string;
  onDelete: () => Promise<ActionResult<void>>;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          render={
            <Button
              ref={triggerRef}
              variant="ghost"
              size="icon"
              className="size-8"
              aria-label={`Acciones de ${name}`}
            >
              <HugeiconsIcon icon={MoreVerticalIcon} strokeWidth={2} />
            </Button>
          }
        />
        <DropdownMenuContent align="end" className="w-auto min-w-40">
          <DropdownMenuItem onClick={onEdit}>
            <HugeiconsIcon icon={Edit03Icon} />
            {editLabel}
          </DropdownMenuItem>
          <DropdownMenuItem disabled={isFirst} onClick={() => onMove(-1)}>
            <HugeiconsIcon icon={ArrowUp01Icon} />
            Subir
          </DropdownMenuItem>
          <DropdownMenuItem disabled={isLast} onClick={() => onMove(1)}>
            <HugeiconsIcon icon={ArrowDown01Icon} />
            Bajar
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem variant="destructive" onClick={() => setConfirmOpen(true)}>
            <HugeiconsIcon icon={Delete02Icon} />
            Eliminar
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        title={deleteTitle}
        description={deleteDescription}
        confirmLabel="Eliminar"
        onConfirm={onDelete}
        onConfirmed={onDeleted}
      />
    </>
  );
}
