"use client";

import { startTransition, useOptimistic, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { SmilePlusIcon } from "@hugeicons/core-free-icons";
import { setCommentReaction } from "@/actions/comments-actions";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { toast } from "@/components/ui/toast";
import {
  reactionEmojis,
  reactionLabels,
  withReaction,
  type CommentResponse,
} from "@/lib/api/comments";

export default function CommentReactions({
  comment,
  readOnly,
  onChanged,
}: {
  comment: CommentResponse;
  readOnly: boolean;
  onChanged: (comment: CommentResponse) => void;
}) {
  const [pickerOpen, setPickerOpen] = useState(false);
  // La reacción cambia de inmediato y regresa sola si la API la rechaza.
  const [reactions, setReaction] = useOptimistic(comment.reactions, withReaction);

  function isMine(emoji: string) {
    return reactions.some((reaction) => reaction.emoji === emoji && reaction.reactedByMe);
  }

  function toggle(emoji: string) {
    const reacted = !isMine(emoji);

    startTransition(async () => {
      setReaction({ emoji, reacted });
      const result = await setCommentReaction(comment.taskId, comment.id, emoji, reacted).catch(
        () => null,
      );

      if (result?.ok) {
        startTransition(() => onChanged(result.data));
      } else {
        toast.add({
          title: "No se pudo guardar la reacción",
          description: result?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  if (readOnly && reactions.length === 0) return null;

  return (
    <div className="flex flex-wrap items-center gap-1.5">
      {reactions.map(({ emoji, count, reactedByMe }) =>
        readOnly ? (
          <Badge
            key={emoji}
            variant="outline"
            role="img"
            aria-label={`${reactionLabels[emoji] ?? emoji}: ${count}`}
          >
            {emoji} {count}
          </Badge>
        ) : (
          <Button
            key={emoji}
            variant={reactedByMe ? "secondary" : "outline"}
            size="sm"
            aria-pressed={reactedByMe}
            aria-label={`${reactionLabels[emoji] ?? emoji}: ${count}`}
            title={reactionLabels[emoji]}
            className={reactedByMe ? "border-primary/50" : undefined}
            onClick={() => toggle(emoji)}
          >
            {emoji} <span className="tabular-nums">{count}</span>
          </Button>
        ),
      )}
      {!readOnly && (
        <Popover open={pickerOpen} onOpenChange={setPickerOpen}>
          <PopoverTrigger
            render={
              <Button variant="ghost" size="icon-sm" aria-label="Reaccionar" title="Reaccionar" />
            }
          >
            <HugeiconsIcon icon={SmilePlusIcon} strokeWidth={2} />
          </PopoverTrigger>
          <PopoverContent align="start" className="w-fit flex-row flex-wrap gap-1 p-1">
            {reactionEmojis.map((emoji) => (
              <Button
                key={emoji}
                variant={isMine(emoji) ? "secondary" : "ghost"}
                size="icon"
                aria-pressed={isMine(emoji)}
                aria-label={reactionLabels[emoji]}
                title={reactionLabels[emoji]}
                className="text-base"
                onClick={() => {
                  setPickerOpen(false);
                  toggle(emoji);
                }}
              >
                {emoji}
              </Button>
            ))}
          </PopoverContent>
        </Popover>
      )}
    </div>
  );
}
