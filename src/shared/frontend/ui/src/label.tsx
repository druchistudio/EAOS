import React, { type LabelHTMLAttributes } from "react";
import { composeClassNames, labelTextStyle } from "./form-control";
import { RequiredIndicator } from "./required-indicator";

/**
 * Accessible label. `required` and `disabled` change presentation.
 * The associated control owns the native required and disabled states.
 */
export interface LabelProps extends LabelHTMLAttributes<HTMLLabelElement> {
  required?: boolean;
  disabled?: boolean;
}

export function Label({ required = false, disabled = false, className, style, children, ...props }: LabelProps) {
  return (
    <label
      {...props}
      data-typography-role="form-label"
      data-required={required ? "true" : undefined}
      data-disabled={disabled ? "true" : undefined}
      className={composeClassNames(
        "inline-flex max-w-full flex-wrap items-center gap-1 text-inherit",
        disabled ? "cursor-not-allowed text-[var(--color-muted-foreground,#334155)]" : undefined,
        className
      )}
      style={{ ...style, ...labelTextStyle }}
    >
      {children}
      {required ? <RequiredIndicator /> : null}
    </label>
  );
}
