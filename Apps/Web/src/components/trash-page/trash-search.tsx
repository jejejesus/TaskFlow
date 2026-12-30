"use client";

import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Search01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { ButtonGroup } from "@/components/ui/button-group";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { TRASH_SEARCH_MAX_LENGTH } from "@/lib/api/trash";

/** Quien la usa le da la búsqueda como `key`, para que el campo cambie con la URL. */
export default function TrashSearch({
  search,
  onSearch,
}: {
  search: string;
  onSearch: (search: string) => void;
}) {
  const [value, setValue] = useState(search);

  return (
    <form
      role="search"
      onSubmit={(event) => {
        event.preventDefault();
        onSearch(value.trim());
      }}
    >
      <Field className="w-full md:max-w-72">
        <FieldLabel htmlFor="trash-search">Buscar</FieldLabel>
        <ButtonGroup>
          <Input
            id="trash-search"
            placeholder="Título o identificador"
            className="w-full"
            maxLength={TRASH_SEARCH_MAX_LENGTH}
            value={value}
            onChange={(event) => setValue(event.target.value)}
          />
          <Button type="submit" variant="outline" aria-label="Buscar">
            <HugeiconsIcon icon={Search01Icon} strokeWidth={2} />
          </Button>
        </ButtonGroup>
      </Field>
    </form>
  );
}
