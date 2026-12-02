import React, { type InputHTMLAttributes } from "react";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  booleanFromBinding,
  choiceControlClass,
  composeClassNames,
  controlRingStyle,
  isMarkedInvalid,
  joinIds
} from "./form-control";

/** Native checkbox. `value` is a boolean, not the input's value attribute. */
export interface CheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "checked" | "onChange"> {
  value?: boolean;
  onValueChange?: (value: boolean) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. Only `true` checks the box. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  pending?: boolean;
}

export function Checkbox({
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
}: CheckboxProps) {
  return (
    <input
      {...props}
      type="checkbox"
      name={name ?? binding?.name}
      checked={booleanFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(choiceControlClass, className)}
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
