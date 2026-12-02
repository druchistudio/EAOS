import React, { type FormHTMLAttributes, type ReactNode } from "react";
import type { UseFormStateResult } from "./form-state";
import { composeClassNames } from "./form-control";

/**
 * Native form. Submission is `useFormState.submit()`.
 * The hook's `onSubmit` remains the application callback.
 */
export interface FormProps<TValues extends Record<string, unknown>>
  extends Omit<FormHTMLAttributes<HTMLFormElement>, "onSubmit"> {
  form: UseFormStateResult<TValues>;
  /** Blocks a new submit. It does not disable the fields inside the form. */
  disabled?: boolean;
  children?: ReactNode;
}

export function Form<TValues extends Record<string, unknown>>({
  form,
  disabled = false,
  className,
  children,
  ...props
}: FormProps<TValues>) {
  return (
    <form
      {...props}
      data-disabled={disabled ? "true" : undefined}
      data-submitting={form.submitting ? "true" : undefined}
      aria-busy={form.submitting ? true : undefined}
      className={composeClassNames("grid min-w-0 max-w-full gap-3", className)}
      onSubmit={(event) => {
        event.preventDefault();
        if (disabled || form.submitting) return;
        void form.submit();
      }}
    >
      {children}
    </form>
  );
}
