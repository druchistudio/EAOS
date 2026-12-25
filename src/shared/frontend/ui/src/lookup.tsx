import React, { useId, useState, type CSSProperties, type ReactNode } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  controlSurfaceStyle,
  inputTextStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass,
  textFromBinding
} from "./form-control";
import { Command, CommandEmpty, CommandGroup, CommandInput, CommandItem, CommandList } from "./foundation/command";
import { Popover, PopoverContent, PopoverTrigger } from "./foundation/popover";

export interface LookupOption {
  readonly id: string;
  readonly label: string;
}

export interface LookupProps {
  /** Selected entity identifier. Explicit value wins over `binding`. */
  value?: string;
  onValueChange?: (value: string) => void;
  binding?: FieldBinding;
  options: readonly LookupOption[];
  placeholder?: string;
  searchPlaceholder?: string;
  emptyText?: string;
  loadingText?: string;
  disabled?: boolean;
  readOnly?: boolean;
  invalid?: boolean;
  /** Mirrors pending/loading for remote search. */
  pending?: boolean;
  describedBy?: string;
  /** When true, options are already filtered by the caller; local cmdk filter is disabled. */
  remoteFilter?: boolean;
  /** Notified when the integrated CommandInput value changes (local or remote). */
  onSearchChange?: (search: string) => void;
  /** Allow clearing the selection back to an empty string. */
  clearable?: boolean;
  clearText?: string;
  /** Optional Choose / secondary action rendered beside the combobox. */
  chooseAction?: ReactNode;
  className?: string;
  style?: CSSProperties;
  id?: string;
  name?: string;
  "aria-label"?: string;
  "aria-labelledby"?: string;
  "aria-invalid"?: boolean | "true" | "false" | "grammar" | "spelling";
  "aria-describedby"?: string;
  "aria-busy"?: boolean | "true" | "false";
}

/**
 * Canonical DruChi Lookup.
 * Internal composition follows the standard shadcn/ui Combobox
 * (Popover + Command). Focus and keyboard behavior are left to those primitives.
 */
export function Lookup({
  value,
  onValueChange,
  binding,
  options,
  placeholder = "Select",
  searchPlaceholder = "Search…",
  emptyText = "No matching records.",
  loadingText = "Loading…",
  disabled = false,
  readOnly = false,
  invalid,
  pending = false,
  describedBy,
  remoteFilter = false,
  onSearchChange,
  clearable = true,
  clearText = "Clear selection",
  chooseAction,
  className,
  style,
  id,
  name,
  "aria-label": ariaLabel,
  "aria-labelledby": ariaLabelledBy,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy
}: LookupProps) {
  const generatedId = useId();
  const controlId = id ?? generatedId;
  const selectedId = textFromBinding(binding, value);
  const selected = options.find((option) => option.id === selectedId) ?? null;
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState("");
  const locked = disabled || readOnly;
  const markedInvalid = isMarkedInvalid(invalid, suppliedInvalid);
  const listEmpty = pending ? loadingText : emptyText;

  function commit(next: string) {
    onValueChange?.(next);
    binding?.onValueChange(next);
    setOpen(false);
    setSearch("");
  }

  return (
    <span className={composeClassNames("eaos-lookup", className)} data-lookup="true" data-pending={pending ? "true" : undefined} style={style}>
      <style>{`
        .eaos-lookup-command-item[data-selected="true"] {
          background: color-mix(in srgb, var(--color-primary, #2563eb) 14%, transparent);
        }
        .eaos-lookup-command-item[aria-disabled="true"] {
          pointer-events: none;
          opacity: 0.5;
        }
      `}</style>
      <input type="hidden" id={controlId} name={name ?? binding?.name} value={selectedId} readOnly />
      <Popover
        open={open}
        onOpenChange={(next) => {
          if (locked) return;
          setOpen(next);
          if (!next) setSearch("");
        }}
      >
        <PopoverTrigger asChild>
          <button
            type="button"
            role="combobox"
            aria-expanded={open}
            aria-label={ariaLabel}
            aria-labelledby={ariaLabelledBy}
            aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
            aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
            aria-busy={pending ? true : suppliedBusy}
            disabled={locked}
            data-invalid={markedInvalid ? "true" : undefined}
            data-readonly={readOnly ? "true" : undefined}
            data-pending={pending ? "true" : undefined}
            className={composeClassNames(textControlClass, "eaos-lookup-trigger")}
            style={{
              ...inputTextStyle,
              ...controlSurfaceStyle,
              display: "inline-flex",
              alignItems: "center",
              justifyContent: "space-between",
              gap: "8px",
              textAlign: "left",
              cursor: locked ? "not-allowed" : "pointer",
              opacity: locked ? 0.65 : 1,
              color: selected ? "var(--color-foreground, #111111)" : "var(--color-placeholder-foreground, #475569)"
            }}
            onBlur={() => binding?.onBlur()}
          >
            <span data-typography-role="form-value" className="eaos-lookup-trigger-label" style={{ overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
              {selected?.label || placeholder}
            </span>
            <span aria-hidden="true" style={{ flexShrink: 0, fontSize: "0.75rem", opacity: 0.7 }}>▾</span>
          </button>
        </PopoverTrigger>
        <PopoverContent style={{ padding: 0 }}>
          <Command shouldFilter={!remoteFilter} label={ariaLabel ?? "Lookup"}>
            <CommandInput
              value={search}
              onValueChange={(next) => {
                setSearch(next);
                onSearchChange?.(next);
              }}
              placeholder={searchPlaceholder}
              disabled={locked}
            />
            <CommandList>
              <CommandEmpty>{listEmpty}</CommandEmpty>
              <CommandGroup>
                {clearable && selectedId ? (
                  <CommandItem value="__clear__" onSelect={() => commit("")}>
                    {clearText}
                  </CommandItem>
                ) : null}
                {options.map((option) => {
                  const active = option.id === selectedId;
                  return (
                    <CommandItem
                      key={option.id}
                      value={`${option.label} ${option.id}`}
                      onSelect={() => commit(option.id)}
                      data-checked={active ? "true" : undefined}
                      style={active
                        ? { background: "color-mix(in srgb, var(--color-primary, #2563eb) 12%, transparent)" }
                        : undefined}
                    >
                      {option.label}
                    </CommandItem>
                  );
                })}
              </CommandGroup>
            </CommandList>
          </Command>
        </PopoverContent>
      </Popover>
      {chooseAction}
    </span>
  );
}
