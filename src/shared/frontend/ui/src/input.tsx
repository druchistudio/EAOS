import React, { type InputHTMLAttributes } from "react";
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

export type InputType = "text" | "email" | "password" | "number" | "tel" | "url" | "search";

/**
 * Text input. `value` and `onValueChange` use the native string, including for
 * `type="number"`. This control does not convert that string to a number.
 */
export interface InputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange"> {
  type?: InputType;
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending` for a later message. This control does not validate. */
  pending?: boolean;
}

export function Input({
  type = "text",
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
}: InputProps) {
  return (
    <input
      {...props}
      type={type}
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
    />
  );
}
