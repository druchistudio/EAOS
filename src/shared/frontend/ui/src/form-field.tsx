import React, { cloneElement, isValidElement, useId, type ReactElement, type ReactNode } from "react";
import { Description } from "./description";
import { errorMessages, type ErrorMessageContent, ErrorMessage } from "./error-message";
import { composeClassNames, joinIds } from "./form-control";
import { Label } from "./label";
import { RadioGroup } from "./radio";
import { RequiredIndicator } from "./required-indicator";

/**
 * Ids and presentation flags for the control inside a field.
 * This object does not include a value, a change handler, or a field binding.
 */
export interface FormFieldControlProps {
  id: string;
  describedBy?: string;
  invalid?: boolean;
  required?: boolean;
  disabled?: boolean;
}

/**
 * Lays out a label, control, description, and error.
 * A single element child receives ids only where that child has not set them.
 * A function child receives {@link FormFieldControlProps} and renders the control.
 */
export interface FormFieldProps {
  id?: string;
  label?: ReactNode;
  description?: ReactNode;
  /** Shown as supplied. An error also marks the control invalid unless `invalid` is set. */
  error?: ErrorMessageContent;
  required?: boolean;
  disabled?: boolean;
  invalid?: boolean;
  className?: string;
  children: ReactElement | ((field: FormFieldControlProps) => ReactNode);
}

function hasContent(content: ReactNode): boolean {
  if (content == null || content === false || content === true) return false;
  if (typeof content === "string") return content.trim().length > 0;
  return true;
}

function presentedControl(child: ReactElement, field: FormFieldControlProps): ReactElement {
  const props = child.props as {
    id?: string;
    describedBy?: string;
    invalid?: boolean;
    required?: boolean;
    disabled?: boolean;
    "aria-describedby"?: string;
    "aria-invalid"?: boolean | "false" | "true" | "grammar" | "spelling";
    "aria-required"?: boolean | "false" | "true";
  };
  if (typeof child.type === "string") {
    return cloneElement(child, {
      id: props.id ?? field.id,
      required: props.required ?? field.required,
      disabled: props.disabled ?? field.disabled,
      "aria-invalid": props["aria-invalid"] ?? (field.invalid ? true : undefined),
      "aria-describedby": joinIds(props["aria-describedby"], field.describedBy),
      "aria-required": props["aria-required"] ?? (field.required ? true : undefined)
    } as Partial<typeof props>);
  }
  return cloneElement(child, {
    id: props.id ?? field.id,
    describedBy: joinIds(props.describedBy, field.describedBy),
    invalid: props.invalid ?? field.invalid,
    required: props.required ?? field.required,
    disabled: props.disabled ?? field.disabled
  } as Partial<typeof props>);
}

export function FormField({
  id,
  label,
  description,
  error,
  required = false,
  disabled = false,
  invalid,
  className,
  children
}: FormFieldProps) {
  const generatedId = useId();
  const element = typeof children === "function" ? undefined : children;
  const childProps = isValidElement(element) ? (element.props as { id?: string }) : undefined;
  const controlId = childProps?.id ?? id ?? generatedId;
  const descriptionId = hasContent(description) ? `${controlId}-description` : undefined;
  const messages = errorMessages(error);
  const errorId = messages.length > 0 ? `${controlId}-error` : undefined;
  const marked = invalid ?? messages.length > 0;
  const field: FormFieldControlProps = {
    id: controlId,
    describedBy: joinIds(descriptionId, errorId),
    invalid: marked ? true : undefined,
    required: required ? true : undefined,
    disabled: disabled ? true : undefined
  };
  const radio = isValidElement(element) && element.type === RadioGroup;
  const control = typeof children === "function" ? children(field) : isValidElement(element) ? presentedControl(element, field) : element;

  return (
    <div
      data-disabled={disabled ? "true" : undefined}
      data-invalid={marked ? "true" : undefined}
      className={composeClassNames("grid min-w-0 max-w-full gap-1", className)}
    >
      {hasContent(label) && !radio ? (
        <Label htmlFor={controlId} required={required} disabled={disabled}>
          {label}
        </Label>
      ) : null}
      {radio && required ? <RequiredIndicator /> : null}
      {control}
      {descriptionId !== undefined ? <Description id={descriptionId}>{description}</Description> : null}
      {errorId !== undefined ? <ErrorMessage id={errorId} errors={error} /> : null}
    </div>
  );
}
