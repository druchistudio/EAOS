import React, { type TextareaHTMLAttributes } from "react";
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

/** Multiline text control. The value remains a string. */
export interface TextareaProps extends Omit<TextareaHTMLAttributes<HTMLTextAreaElement>, "value" | "onChange"> {
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  pending?: boolean;
}

export function Textarea({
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
}: TextareaProps) {
  return (
    <textarea
      data-typography-role="form-value"
      data-typography-placeholder="form-placeholder"
      {...props}
      name={name ?? binding?.name}
      value={textFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(textControlClass, "min-h-24 resize-y", className)}
      style={{ ...controlSurfaceStyle, ...controlRingStyle, minHeight: "72px", ...style, ...inputTextStyle }}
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
