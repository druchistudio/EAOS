import React, { type InputHTMLAttributes } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  controlRingStyle,
  controlSurfaceStyle,
  inputTextStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass,
  textFromBinding
} from "./form-control";

/**
 * Date-only input. `value` is a `YYYY-MM-DD` string or empty.
 * The control does not parse it, convert it to a `Date`, or attach a timezone.
 */
export interface DatePickerProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange"> {
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. Non-strings are empty. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending`. This control does not validate. */
  pending?: boolean;
}

export function DatePicker({
  value,
  onValueChange,
  binding,
  invalid,
  describedBy,
  pending = false,
  className,
  style,
  name,
  onBlur,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  ...props
}: DatePickerProps) {
  return (
    <input
      {...props}
      type="date"
      name={name ?? binding?.name}
      value={textFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(textControlClass, className)}
      style={{ ...inputTextStyle, ...controlSurfaceStyle, ...controlRingStyle, ...style }}
      onChange={(event) => {
        const next = event.currentTarget.value;
        onValueChange?.(next);
        binding?.onValueChange(next);
      }}
      onBlur={(event) => {
        onBlur?.(event);
        binding?.onBlur();
      }}
    />
  );
}
