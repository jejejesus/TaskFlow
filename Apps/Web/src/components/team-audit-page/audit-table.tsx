import LocalDateTime from "@/components/local-datetime";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { AuditLogResponse } from "@/lib/api/audit";
import { getAuditDescription } from "@/lib/util/audit";
import { auditActionLabels } from "@/lib/util/constants";
import { stackedTable } from "@/lib/util/stacked-table";
import { cn } from "@/lib/util/utils";

export default function AuditTable({ entries }: { entries: AuditLogResponse[] }) {
  return (
    <Table className={stackedTable.table}>
      <TableHeader className={stackedTable.header}>
        <TableRow>
          <TableHead>Fecha</TableHead>
          <TableHead>Persona</TableHead>
          <TableHead>Acción</TableHead>
          <TableHead>Descripción</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody className={stackedTable.body}>
        {entries.map((entry) => (
          <TableRow key={entry.id} className={stackedTable.row}>
            <TableCell className={cn("text-muted-foreground max-md:order-2", stackedTable.cell)}>
              <LocalDateTime value={entry.createdAt} withTime />
            </TableCell>
            <TableCell className={cn("font-medium", stackedTable.full)}>
              {entry.actorName ?? "Usuario"}
            </TableCell>
            <TableCell className={cn("max-md:order-2", stackedTable.cell)}>
              <Badge variant="outline">{auditActionLabels[entry.action] ?? "Otra"}</Badge>
            </TableCell>
            <TableCell
              className={cn(
                "min-w-64 wrap-anywhere whitespace-normal max-md:order-1",
                stackedTable.full,
              )}
            >
              {getAuditDescription(entry)}
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
