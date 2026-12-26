import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { WITHOUT_LIST, type ListFilterValue, type ProjectListResponse } from "@/lib/api/lists";

const ALL_VALUE = "all";

/** Elige qué lista del proyecto se muestra en el kanban y en la tabla. */
export default function ListFilter({
  lists,
  value,
  onValueChange,
}: {
  lists: ProjectListResponse[];
  value: ListFilterValue;
  onValueChange: (value: ListFilterValue) => void;
}) {
  const options = [
    { value: ALL_VALUE, label: "Todas las listas" },
    ...lists.map((list) => ({ value: list.id, label: list.name })),
    { value: WITHOUT_LIST, label: "Sin lista" },
  ];

  return (
    <Select
      items={options}
      value={value ?? ALL_VALUE}
      onValueChange={(next) => onValueChange(!next || next === ALL_VALUE ? undefined : next)}
    >
      <SelectTrigger aria-label="Lista" className="w-full min-w-0 sm:w-56">
        <SelectValue className="truncate" />
      </SelectTrigger>
      <SelectContent alignItemWithTrigger={false} align="start" className="max-w-72">
        <SelectGroup>
          {options.map((option) => (
            <SelectItem key={option.value} value={option.value}>
              <span className="truncate">{option.label}</span>
            </SelectItem>
          ))}
        </SelectGroup>
      </SelectContent>
    </Select>
  );
}
