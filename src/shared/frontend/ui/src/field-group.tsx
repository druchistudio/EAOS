import React, { useId, type FieldsetHTMLAttributes, type ReactNode } from "react";
import { composeClassNames, joinIds } from "./form-control";

/** Groups related controls. Disabled is the native fieldset disabled state. */
export interface FieldGroupProps extends FieldsetHTMLAttributes<HTMLFieldSetElement> {
  legend: ReactNode;
  description?: ReactNode;
}

export function FieldGroup({
  legend,
  description,
  className,
  children,
  id,
  "aria-describedby": describedBy,
  ...props
}: FieldGroupProps) {
  const generatedId = useId();
  const descriptionId = description != null && description !== false && description !== "" ? `${id ?? generatedId}-description` : undefined;
  return (
    <fieldset
      {...props}
      id={id}
      aria-describedby={joinIds(descriptionId, describedBy)}
      className={composeClassNames("m-0 min-w-0 max-w-full border-0 p-0", className)}
    >
      <legend className="text-[length:var(--eaos-font-body,1rem)] text-inherit">{legend}</legend>
      {descriptionId !== undefined ? (
        <p id={descriptionId} className="m-0 max-w-full text-[length:var(--eaos-font-body,1rem)] text-inherit">
          {description}
        </p>
      ) : null}
      {children}
    </fieldset>
  );
}
