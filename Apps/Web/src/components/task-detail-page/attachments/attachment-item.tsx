"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";
import {
  Csv01Icon,
  Delete02Icon,
  Doc01Icon,
  Download01Icon,
  File01Icon,
  Image01Icon,
  Pdf01Icon,
  Ppt01Icon,
  Txt01Icon,
  Xls01Icon,
  Zip01Icon,
} from "@hugeicons/core-free-icons";
import { deleteAttachment } from "@/actions/attachments-actions";
import ConfirmPopover from "@/components/confirm-popover";
import ImageViewer from "@/components/image-viewer";
import LocalDateTime from "@/components/local-datetime";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import {
  formatFileSize,
  getAttachmentPath,
  getExtension,
  type AttachmentResponse,
} from "@/lib/api/attachments";

const icons: Record<string, IconSvgElement> = {
  ".jpg": Image01Icon,
  ".jpeg": Image01Icon,
  ".png": Image01Icon,
  ".webp": Image01Icon,
  ".gif": Image01Icon,
  ".pdf": Pdf01Icon,
  ".doc": Doc01Icon,
  ".docx": Doc01Icon,
  ".odt": Doc01Icon,
  ".xls": Xls01Icon,
  ".xlsx": Xls01Icon,
  ".ods": Xls01Icon,
  ".ppt": Ppt01Icon,
  ".pptx": Ppt01Icon,
  ".odp": Ppt01Icon,
  ".txt": Txt01Icon,
  ".md": Txt01Icon,
  ".csv": Csv01Icon,
  ".zip": Zip01Icon,
};

export default function AttachmentItem({
  attachment,
  onDeleted,
}: {
  attachment: AttachmentResponse;
  onDeleted: () => void;
}) {
  const deleteRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const { id, taskId, name, previewUrl } = attachment;
  const download = (
    <Button
      variant="ghost"
      size="icon"
      nativeButton={false}
      aria-label={`Descargar ${name}`}
      title="Descargar"
      render={<a href={getAttachmentPath(taskId, id)} />}
    >
      <HugeiconsIcon icon={Download01Icon} strokeWidth={2} />
    </Button>
  );

  return (
    <li className="flex min-w-0 items-center gap-3 px-3 py-2">
      {previewUrl ? (
        <ImageViewer src={previewUrl} name={name} className="shrink-0" actions={download}>
          <img
            src={previewUrl}
            alt=""
            loading="lazy"
            className="size-10 rounded-md border object-cover"
          />
        </ImageViewer>
      ) : (
        <span className="flex size-10 shrink-0 items-center justify-center rounded-md border bg-muted text-muted-foreground">
          <HugeiconsIcon
            icon={icons[getExtension(name)] ?? File01Icon}
            strokeWidth={2}
            className="size-5"
          />
        </span>
      )}
      <div className="flex min-w-0 flex-1 flex-col">
        <span className="truncate text-sm font-medium" title={name}>
          {name}
        </span>
        <span className="text-xs wrap-anywhere text-muted-foreground">
          {formatFileSize(attachment.sizeBytes)} · {attachment.uploadedByName} ·{" "}
          <LocalDateTime value={attachment.createdAt} withTime />
        </span>
      </div>
      <div className="flex shrink-0 items-center">
        {download}
        {attachment.canDelete && (
          <Button
            ref={deleteRef}
            variant="ghost"
            size="icon"
            aria-label={`Eliminar ${name}`}
            title="Eliminar"
            onClick={() => setConfirmOpen(true)}
          >
            <HugeiconsIcon icon={Delete02Icon} strokeWidth={2} />
          </Button>
        )}
      </div>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={deleteRef}
        title="¿Eliminar archivo?"
        description={`Se eliminará "${name}". Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        onConfirm={() => deleteAttachment(taskId, id)}
        onConfirmed={() => {
          toast.add({ title: "Archivo eliminado", type: "success" });
          onDeleted();
        }}
      />
    </li>
  );
}
