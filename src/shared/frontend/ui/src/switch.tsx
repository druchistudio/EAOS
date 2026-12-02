import React, { type InputHTMLAttributes } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  booleanFromBinding,
  composeClassNames,
  controlRingStyle,
  isMarkedInvalid,
  joinIds,
  switchControlClass
} from "./form-control";

/**
 * Boolean switch built on a native checkbox. Space activates it.
 * `value` is a boolean. Only a binding value of `true` turns the switch on.
 */
export interface SwitchProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "role" | "value" | "checked" | "onChange"> {
  value?: boolean;
  onValueChange?: (value: boolean) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  pending?: boolean;
}

export function Switch({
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
}: SwitchProps) {
  const checked = booleanFromBinding(binding, value);
  return (
    <input
      {...props}
      type="checkbox"
      role="switch"
      name={name ?? binding?.name}
      checked={checked}
      aria-checked={checked}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(switchControlClass, className)}
      style={{ ...controlRingStyle, ...style }}
      onChange={(event) => {
        const next = event.currentTarget.checked;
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
