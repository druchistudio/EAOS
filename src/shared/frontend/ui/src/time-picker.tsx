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
 * Time-only input. `value` is the native time string, normally `HH:mm`.
 * The default step is 60 seconds. The control does not attach a timezone or a date.
 */
export interface TimePickerProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange"> {
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. Non-strings are empty. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending`. This control does not validate. */
  pending?: boolean;
}

export function TimePicker({
  value,
  onValueChange,
  binding,
  invalid,
  describedBy,
  pending = false,
  step = 60,
  className,
  style,
  name,
  onBlur,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  ...props
}: TimePickerProps) {
  return (
    <input
      {...props}
      type="time"
      step={step}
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
