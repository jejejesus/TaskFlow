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
import { auditActionLabels } from "@/lib/util/constants";

export default function AuditTable({ entries }: { entries: AuditLogResponse[] }) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Fecha</TableHead>
          <TableHead>Persona</TableHead>
          <TableHead>Acción</TableHead>
          <TableHead>Descripción</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {entries.map((entry) => (
          <TableRow key={entry.id}>
            <TableCell className="text-muted-foreground">
              <LocalDateTime value={entry.createdAt} withTime />
            </TableCell>
            <TableCell className="font-medium">{entry.actorName ?? "Usuario"}</TableCell>
            <TableCell>
              <Badge variant="outline">{auditActionLabels[entry.action] ?? "Otra"}</Badge>
            </TableCell>
            <TableCell className="min-w-64 wrap-anywhere whitespace-normal">
              {entry.description}
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
