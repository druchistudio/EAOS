import React, { useId, type AriaAttributes, type ReactNode } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  controlRingStyle,
  controlSurfaceStyle,
  inputTextStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass
} from "./form-control";
import { Label } from "./label";

/**
 * Date-only range. `start` and `end` are `YYYY-MM-DD` strings or empty.
 * They are not timestamps, and a reversed range is not reordered.
 */
export interface DateRangeValue {
  readonly start: string;
  readonly end: string;
}

export interface DateRangePickerProps {
  id?: string;
  name?: string;
  value?: DateRangeValue;
  onValueChange?: (value: DateRangeValue) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. Other values are an empty range. */
  binding?: FieldBinding;
  startLabel: ReactNode;
  endLabel: ReactNode;
  min?: string;
  max?: string;
  disabled?: boolean;
  required?: boolean;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending`. This control does not validate. */
  pending?: boolean;
  className?: string;
  onBlur?: () => void;
  "aria-invalid"?: AriaAttributes["aria-invalid"];
  "aria-describedby"?: string;
  "aria-busy"?: boolean | "true" | "false";
}

function isDateRange(value: unknown): value is DateRangeValue {
  if (value === null || typeof value !== "object" || Array.isArray(value)) return false;
  const record = value as { start?: unknown; end?: unknown };
  return typeof record.start === "string" && typeof record.end === "string";
}

function selectedRange(binding: FieldBinding | undefined, value: DateRangeValue | undefined): DateRangeValue {
  if (value !== undefined) return { start: value.start, end: value.end };
  return isDateRange(binding?.value) ? { start: binding.value.start, end: binding.value.end } : { start: "", end: "" };
}

/** Zero-padded `YYYY-MM-DD` strings compare in calendar order. */
function rangeReversed(range: DateRangeValue): boolean {
  return range.start.length > 0 && range.end.length > 0 && range.start > range.end;
}

export function DateRangePicker({
  id,
  name,
  value,
  onValueChange,
  binding,
  startLabel,
  endLabel,
  min,
  max,
  disabled = false,
  required = false,
  invalid,
  describedBy,
  pending = false,
  className,
  onBlur,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy
}: DateRangePickerProps) {
  const generatedId = useId();
  const baseId = id ?? generatedId;
  const groupName = name ?? binding?.name;
  const range = selectedRange(binding, value);
  const reversed = rangeReversed(range);
  const marked = isMarkedInvalid(invalid, suppliedInvalid) || reversed;
  const described = joinIds(describedBy, suppliedDescribedBy);
  const publish = (next: DateRangeValue) => {
    onValueChange?.(next);
    binding?.onValueChange(next);
  };
  const blur = () => {
    onBlur?.();
    binding?.onBlur();
  };
  return (
    <fieldset
      id={baseId}
      disabled={disabled}
      data-invalid={marked ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={marked ? true : ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={described}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames("m-0 tw:grid min-w-0 max-w-full gap-2 border-0 p-0", className)}
    >
      <div className="tw:grid tw:gap-1">
        <Label htmlFor={`${baseId}-start`} required={required} disabled={disabled}>
          {startLabel}
        </Label>
        <input
          id={`${baseId}-start`}
          type="date"
          name={groupName === undefined ? undefined : `${groupName}-start`}
          value={range.start}
          min={min}
          max={max}
          required={required}
          disabled={disabled}
          data-invalid={marked ? "true" : undefined}
          data-pending={pending ? "true" : undefined}
          aria-invalid={marked ? true : undefined}
          aria-describedby={described}
          aria-busy={pending ? true : undefined}
          className={textControlClass}
          style={{ ...inputTextStyle, ...controlSurfaceStyle, ...controlRingStyle }}
          onChange={(event) => publish({ start: event.currentTarget.value, end: range.end })}
          onBlur={blur}
        />
      </div>
      <div className="tw:grid tw:gap-1">
        <Label htmlFor={`${baseId}-end`} required={required} disabled={disabled}>
          {endLabel}
        </Label>
        <input
          id={`${baseId}-end`}
          type="date"
          name={groupName === undefined ? undefined : `${groupName}-end`}
          value={range.end}
          min={min}
          max={max}
          required={required}
          disabled={disabled}
          data-invalid={marked ? "true" : undefined}
          data-pending={pending ? "true" : undefined}
          aria-invalid={marked ? true : undefined}
          aria-describedby={described}
          aria-busy={pending ? true : undefined}
          className={textControlClass}
          style={{ ...inputTextStyle, ...controlSurfaceStyle, ...controlRingStyle }}
          onChange={(event) => publish({ start: range.start, end: event.currentTarget.value })}
          onBlur={blur}
        />
      </div>
    </fieldset>
  );
}
