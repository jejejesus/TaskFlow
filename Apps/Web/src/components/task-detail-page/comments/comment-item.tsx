"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon, Edit03Icon } from "@hugeicons/core-free-icons";
import { deleteComment } from "@/actions/comments-actions";
import ConfirmPopover from "@/components/confirm-popover";
import LocalDateTime from "@/components/local-datetime";
import Markdown from "@/components/markdown";
import { AssigneeAvatar } from "@/components/task-assignees";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { CommentResponse } from "@/lib/api/comments";
import CommentEditor from "./comment-editor";
import CommentReactions from "./comment-reactions";

export default function CommentItem({
  comment,
  teamId,
  readOnly,
  onEditingChange,
  onChanged,
  onDeleted,
}: {
  comment: CommentResponse;
  teamId: string | null;
  readOnly: boolean;
  onEditingChange: (editing: boolean) => void;
  onChanged: (comment: CommentResponse) => void;
  onDeleted: () => void;
}) {
  const deleteRef = useRef<HTMLButtonElement>(null);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const { authorName, authorPhotoUrl } = comment;

  function changeEditing(next: boolean) {
    setEditing(next);
    onEditingChange(next);
  }

  return (
    <article
      aria-label={`Comentario de ${authorName}`}
      className="flex min-w-0 flex-col gap-2 rounded-lg border p-3"
    >
      <div className="flex min-w-0 items-center gap-2">
        <AssigneeAvatar assignee={{ name: authorName, profilePhotoUrl: authorPhotoUrl }} />
        <div className="flex min-w-0 flex-1 flex-wrap items-baseline gap-x-2">
          <span className="min-w-0 text-sm font-medium wrap-anywhere">{authorName}</span>
          <span className="text-xs text-muted-foreground">
            <LocalDateTime value={comment.createdAt} withTime />
            {comment.editedAt && " (editado)"}
          </span>
        </div>
        {comment.canEdit && !editing && (
          <Button
            variant="ghost"
            size="icon"
            aria-label="Editar comentario"
            title="Editar"
            onClick={() => changeEditing(true)}
          >
            <HugeiconsIcon icon={Edit03Icon} strokeWidth={2} />
          </Button>
        )}
        {comment.canDelete && !editing && (
          <Button
            ref={deleteRef}
            variant="ghost"
            size="icon"
            aria-label={`Eliminar comentario de ${authorName}`}
            title="Eliminar"
            onClick={() => setConfirmOpen(true)}
          >
            <HugeiconsIcon icon={Delete02Icon} strokeWidth={2} />
          </Button>
        )}
      </div>
      {editing ? (
        <CommentEditor
          taskId={comment.taskId}
          teamId={teamId}
          comment={comment}
          label="Editar comentario"
          submitLabel="Guardar"
          onSaved={(saved) => {
            changeEditing(false);
            onChanged(saved);
          }}
          onCancel={() => changeEditing(false)}
        />
      ) : (
        <Markdown>{comment.body}</Markdown>
      )}
      <CommentReactions comment={comment} readOnly={readOnly} onChanged={onChanged} />
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={deleteRef}
        title="¿Eliminar comentario?"
        description="Esta acción no se puede deshacer."
        confirmLabel="Eliminar"
        onConfirm={() => deleteComment(comment.taskId, comment.id)}
        onConfirmed={() => {
          toast.add({ title: "Comentario eliminado", type: "success" });
          onDeleted();
        }}
      />
    </article>
  );
}
