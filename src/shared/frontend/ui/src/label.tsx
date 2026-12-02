import React, { type LabelHTMLAttributes } from "react";
import { composeClassNames } from "./form-control";
import { RequiredIndicator } from "./required-indicator";

/**
 * Accessible label. `required` and `disabled` change presentation.
 * The associated control owns the native required and disabled states.
 */
export interface LabelProps extends LabelHTMLAttributes<HTMLLabelElement> {
  required?: boolean;
  disabled?: boolean;
}

export function Label({ required = false, disabled = false, className, children, ...props }: LabelProps) {
  return (
    <label
      {...props}
      data-required={required ? "true" : undefined}
      data-disabled={disabled ? "true" : undefined}
      className={composeClassNames(
        "inline-flex max-w-full flex-wrap items-center gap-1 text-[length:var(--eaos-font-body,1rem)] text-inherit",
        disabled ? "cursor-not-allowed opacity-50" : undefined,
        className
      )}
    >
      {children}
      {required ? <RequiredIndicator /> : null}
    </label>
  );
}
