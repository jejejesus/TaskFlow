"use client";

import { useTransition } from "react";
import { useRouter } from "next/navigation";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";

/** Error al cargar en el servidor; reintentar vuelve a pedir los datos de la página. */
export default function ProjectsError({ message }: { message: string }) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  return (
    <div className="flex flex-col items-start gap-2 pt-2">
      <Alert variant="destructive" className="max-w-md" role="alert">
        <AlertTitle>Error al cargar datos</AlertTitle>
        <AlertDescription>{message}</AlertDescription>
      </Alert>
      <Button
        variant="outline"
        disabled={isPending}
        onClick={() => startTransition(() => router.refresh())}
      >
        {isPending && <Spinner />}
        Reintentar
      </Button>
    </div>
  );
}
