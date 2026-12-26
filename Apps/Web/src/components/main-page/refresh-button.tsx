"use client";

import { useTransition } from "react";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";

/** Vuelve a pedir al servidor todos los datos de la página. */
export default function RefreshButton() {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  return (
    <Button
      variant="ghost"
      disabled={isPending}
      onClick={() => startTransition(() => router.refresh())}
    >
      {isPending && <Spinner />}
      Recargar
    </Button>
  );
}
