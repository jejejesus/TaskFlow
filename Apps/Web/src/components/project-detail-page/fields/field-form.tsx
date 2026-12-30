import { useRef, useState, type SubmitEvent } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  Add01Icon,
  ArrowDown01Icon,
  ArrowUp01Icon,
  Delete02Icon,
} from "@hugeicons/core-free-icons";
import IconButton from "@/components/icon-button";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Field, FieldDescription, FieldError, FieldLabel, FieldTitle } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import {
  CustomFieldType,
  customFieldTypeLabels,
  FIELD_NAME_MAX_LENGTH,
  FIELD_OPTION_MAX_LENGTH,
  MAX_OPTIONS_PER_FIELD,
  type CustomFieldResponse,
} from "@/lib/api/custom-fields";
import { countTasks } from "./count-tasks";

const typeOptions = Object.entries(customFieldTypeLabels).map(([value, label]) => ({
  value,
  label,
}));

type OptionDraft = { key: string; id?: string; name: string };

export type FieldDetails = {
  name: string;
  type: CustomFieldType;
  isRequired: boolean;
  /** Solo en una lista. */
  options?: { id?: string; name: string }[];
};

/** Un campo nuevo (`field` null) o existente. Solo hay uno abierto a la vez. */
export default function FieldForm({
  field,
  saving,
  onCancel,
  onSubmit,
}: {
  field: CustomFieldResponse | null;
  saving: boolean;
  onCancel: () => void;
  onSubmit: (details: FieldDetails) => void;
}) {
  const [name, setName] = useState(field?.name ?? "");
  const [type, setType] = useState(field?.type ?? CustomFieldType.Text);
  const [isRequired, setIsRequired] = useState(field?.isRequired ?? false);
  const [options, setOptions] = useState<OptionDraft[]>(
    () =>
      field?.options.map((option) => ({ key: option.id, id: option.id, name: option.name })) ?? [
        { key: "new-0", name: "" },
      ],
  );
  const nextKey = useRef(1);
  const [focusedKey, setFocusedKey] = useState<string | null>(null);
  const [nameError, setNameError] = useState<string | null>(null);
  const [optionsError, setOptionsError] = useState<string | null>(null);

  const isList = type === CustomFieldType.List;
  const lostOptions =
    field?.options.filter(
      (option) => option.taskCount > 0 && !options.some((draft) => draft.id === option.id),
    ) ?? [];

  function changeOptions(next: OptionDraft[]) {
    setOptions(next);
    setOptionsError(null);
  }

  function addOption(index = options.length) {
    if (options.length >= MAX_OPTIONS_PER_FIELD) return;
    const key = `new-${nextKey.current++}`;
    setFocusedKey(key);
    changeOptions(options.toSpliced(index, 0, { key, name: "" }));
  }

  function moveOption(index: number, step: 1 | -1) {
    const option = options[index];
    changeOptions(options.toSpliced(index, 1).toSpliced(index + step, 0, option));
  }

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;
    if (!name.trim()) {
      setNameError("El nombre es obligatorio.");
      return;
    }

    // Una opción nueva sin texto se ignora; borrar el nombre de una existente es un error.
    const filled = options.filter((option) => option.id || option.name.trim());
    if (isList) {
      const names = filled.map((option) => option.name.trim().toUpperCase());
      const problem =
        filled.length === 0
          ? "Agrega al menos una opción."
          : names.includes("")
            ? "Escribe el nombre de cada opción, o elimínala."
            : new Set(names).size !== names.length
              ? "Hay opciones repetidas."
              : null;
      if (problem) {
        setOptionsError(problem);
        return;
      }
    }

    onSubmit({
      name,
      type,
      isRequired: isRequired && type !== CustomFieldType.Checkbox,
      options: isList ? filled.map((option) => ({ id: option.id, name: option.name })) : undefined,
    });
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-3 p-3">
      <Field data-invalid={nameError ? true : undefined}>
        <FieldLabel htmlFor="field-name">Nombre</FieldLabel>
        <Input
          id="field-name"
          autoFocus
          value={name}
          onChange={(event) => {
            setName(event.target.value);
            setNameError(null);
          }}
          maxLength={FIELD_NAME_MAX_LENGTH}
          aria-invalid={nameError ? true : undefined}
          aria-describedby={nameError ? "field-name-error" : undefined}
          disabled={saving}
        />
        {nameError && <FieldError id="field-name-error">{nameError}</FieldError>}
      </Field>

      {field ? (
        <Field>
          <FieldTitle>Tipo</FieldTitle>
          <p className="text-sm">{customFieldTypeLabels[type]}</p>
          <FieldDescription>El tipo no se puede cambiar.</FieldDescription>
        </Field>
      ) : (
        <Field>
          <FieldLabel htmlFor="field-type">Tipo</FieldLabel>
          <Select
            items={typeOptions}
            value={String(type)}
            onValueChange={(value) => {
              if (value) setType(Number(value));
            }}
            disabled={saving}
          >
            <SelectTrigger id="field-type" className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectGroup>
                {typeOptions.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        </Field>
      )}

      {isList && (
        <Field data-invalid={optionsError ? true : undefined}>
          <FieldTitle>Opciones</FieldTitle>
          <ul className="flex flex-col gap-1">
            {options.map((option, index) => {
              const label = option.name.trim() || `opción ${index + 1}`;
              return (
                <li key={option.key} className="flex items-center gap-1">
                  <Input
                    aria-label={`Opción ${index + 1}`}
                    autoFocus={option.key === focusedKey}
                    value={option.name}
                    onChange={(event) =>
                      changeOptions(options.with(index, { ...option, name: event.target.value }))
                    }
                    onKeyDown={(event) => {
                      // Enter agrega otra opción, en lugar de guardar el campo.
                      if (event.key === "Enter" && !event.nativeEvent.isComposing) {
                        event.preventDefault();
                        addOption(index + 1);
                      }
                    }}
                    maxLength={FIELD_OPTION_MAX_LENGTH}
                    disabled={saving}
                  />
                  <IconButton
                    icon={ArrowUp01Icon}
                    label={`Subir ${label}`}
                    disabled={saving || index === 0}
                    onClick={() => moveOption(index, -1)}
                  />
                  <IconButton
                    icon={ArrowDown01Icon}
                    label={`Bajar ${label}`}
                    disabled={saving || index === options.length - 1}
                    onClick={() => moveOption(index, 1)}
                  />
                  <IconButton
                    icon={Delete02Icon}
                    label={`Eliminar ${label}`}
                    disabled={saving}
                    onClick={() => changeOptions(options.toSpliced(index, 1))}
                  />
                </li>
              );
            })}
          </ul>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            className="w-fit!"
            disabled={saving || options.length >= MAX_OPTIONS_PER_FIELD}
            onClick={() => addOption()}
          >
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Agregar opción
          </Button>
          {optionsError && <FieldError>{optionsError}</FieldError>}
        </Field>
      )}

      {lostOptions.length > 0 && (
        <Alert variant="destructive" role="alert">
          <AlertTitle>Se perderán valores al guardar</AlertTitle>
          <AlertDescription>
            <ul className="list-disc pl-4">
              {lostOptions.map((option) => (
                <li key={option.id} className="wrap-anywhere">
                  {countTasks(option.taskCount)} con &quot;{option.name}&quot;
                </li>
              ))}
            </ul>
          </AlertDescription>
        </Alert>
      )}

      {type !== CustomFieldType.Checkbox && (
        <Field orientation="horizontal">
          <Checkbox
            id="field-required"
            checked={isRequired}
            onCheckedChange={setIsRequired}
            disabled={saving}
          />
          <FieldLabel htmlFor="field-required">Obligatorio al crear o editar una tarea</FieldLabel>
        </Field>
      )}

      <div className="flex justify-end gap-2">
        <Button type="button" variant="outline" disabled={saving} onClick={onCancel}>
          Cancelar
        </Button>
        <Button
          type="submit"
          variant={lostOptions.length > 0 ? "destructive" : "default"}
          disabled={saving}
        >
          {saving && <Spinner />}
          {field ? "Guardar" : "Agregar"}
        </Button>
      </div>
    </form>
  );
}
