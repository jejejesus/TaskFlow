import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon, ArrowRight01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { Pagination, PaginationContent, PaginationItem } from "@/components/ui/pagination";
import type { PagedResponse } from "@/lib/api/helper";

/** Total de resultados y botones para cambiar de página. */
export default function PageNavigation({
  result,
  singular,
  plural,
  disabled,
  onPageChange,
}: {
  result: PagedResponse<unknown>;
  singular: string;
  plural: string;
  disabled: boolean;
  onPageChange: (page: number) => void;
}) {
  const { page, totalPages, totalCount } = result;

  return (
    <div className="flex flex-wrap items-center gap-x-6 gap-y-2 text-xs/relaxed text-muted-foreground">
      <p>
        {totalCount} {totalCount === 1 ? singular : plural}
      </p>
      {totalPages > 1 && (
        <Pagination aria-label="Paginación" className="mx-0 w-auto">
          <PaginationContent className="gap-2">
            <PaginationItem>
              <Button
                variant="outline"
                disabled={disabled || page <= 1}
                onClick={() => onPageChange(page - 1)}
              >
                <HugeiconsIcon icon={ArrowLeft01Icon} strokeWidth={2} data-icon="inline-start" />
                Anterior
              </Button>
            </PaginationItem>
            <PaginationItem aria-live="polite">
              Página {page} de {totalPages}
            </PaginationItem>
            <PaginationItem>
              <Button
                variant="outline"
                disabled={disabled || page >= totalPages}
                onClick={() => onPageChange(page + 1)}
              >
                Siguiente
                <HugeiconsIcon icon={ArrowRight01Icon} strokeWidth={2} data-icon="inline-end" />
              </Button>
            </PaginationItem>
          </PaginationContent>
        </Pagination>
      )}
    </div>
  );
}
