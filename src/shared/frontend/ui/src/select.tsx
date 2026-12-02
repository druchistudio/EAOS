import React, { type SelectHTMLAttributes } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  controlRingStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass,
  textFromBinding
} from "./form-control";

/**
 * Native single select. Option and optgroup children keep their string values.
 * The selected value is that string, not a coerced application type.
 */
export interface SelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, "value" | "onChange" | "multiple"> {
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  pending?: boolean;
}

export function Select({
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
  children,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  ...props
}: SelectProps) {
  return (
    <select
      {...props}
      name={name ?? binding?.name}
      value={textFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(textControlClass, className)}
      style={{ ...controlRingStyle, ...style }}
      onChange={(event) => {
        const next = event.currentTarget.value;
        onValueChange?.(next);
        binding?.onValueChange(next);
      }}
      onBlur={(event) => {
        onBlur?.(event);
        binding?.onBlur();
      }}
    >
      {children}
    </select>
  );
}
