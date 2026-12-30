import React, { useId, useState, type FieldsetHTMLAttributes, type ReactNode } from "react";
import { composeClassNames, formDescriptionTextStyle, formSectionTitleTextStyle, joinIds } from "./form-control";

/** Groups related controls. Disabled is the native fieldset disabled state. */
export interface FieldGroupProps extends FieldsetHTMLAttributes<HTMLFieldSetElement> {
  legend: ReactNode;
  description?: ReactNode;
  collapsible?: boolean;
  defaultExpanded?: boolean;
  expanded?: boolean;
  onExpandedChange?: (expanded: boolean) => void;
  invalid?: boolean;
}

export function FieldGroup({
  legend,
  description,
  className,
  children,
  id,
  collapsible = false,
  defaultExpanded = true,
  expanded,
  onExpandedChange,
  invalid = false,
  "aria-describedby": describedBy,
  ...props
}: FieldGroupProps) {
  const generatedId = useId();
  const descriptionId = description != null && description !== false && description !== "" ? `${id ?? generatedId}-description` : undefined;
  const [uncontrolledExpanded, setUncontrolledExpanded] = useState(defaultExpanded);
  const isExpanded = expanded ?? uncontrolledExpanded;
  function toggle() {
    const next = !isExpanded;
    if (expanded === undefined) setUncontrolledExpanded(next);
    onExpandedChange?.(next);
  }
  return (
    <fieldset
      {...props}
      id={id}
      data-expanded={collapsible ? String(isExpanded) : undefined}
      data-invalid={invalid ? "true" : undefined}
      aria-describedby={joinIds(descriptionId, describedBy)}
      className={composeClassNames("tw:m-0 min-w-0 tw:max-w-full border-0 p-0", className)}
    >
      <legend data-typography-role="form-section-title" className="tw:text-inherit" style={{ ...formSectionTitleTextStyle, background: "var(--color-secondary, #e8eef6)", color: "var(--color-secondary-foreground, #243044)", borderRadius: 6, padding: "4px 8px" }}>
        {collapsible ? (
          <button type="button" data-typography-role="form-section-title" aria-expanded={isExpanded} onClick={toggle} style={{ ...formSectionTitleTextStyle, border: 0, background: "transparent", color: "inherit", cursor: "pointer" }}>
            <span aria-hidden="true">{isExpanded ? "▾" : "▸"} </span>
            {legend}
          </button>
        ) : legend}
        {invalid ? <span data-typography-role="form-error" role="status"> Contains invalid fields</span> : null}
      </legend>
      {descriptionId !== undefined && (!collapsible || isExpanded) ? (
        <p data-typography-role="form-description" id={descriptionId} className="tw:m-0 tw:max-w-full tw:text-inherit" style={formDescriptionTextStyle}>
          {description}
        </p>
      ) : null}
      {!collapsible || isExpanded ? children : null}
    </fieldset>
  );
}
