import React, { useId, useState, type ReactNode } from "react";
import { composeClassNames, formDescriptionTextStyle, formSectionTitleTextStyle } from "./form-control";

const headings = {
  2: "h2",
  3: "h3",
  4: "h4",
  5: "h5",
  6: "h6"
} as const;

/** A logical part of a form. The heading level defaults to 2 so nested sections can choose a deeper level. */
export interface FormSectionProps {
  id?: string;
  title: ReactNode;
  description?: ReactNode;
  headingLevel?: keyof typeof headings;
  className?: string;
  children?: ReactNode;
  /** When true, the title bar toggles the section body. */
  collapsible?: boolean;
  defaultExpanded?: boolean;
  expanded?: boolean;
  onExpandedChange?: (expanded: boolean) => void;
  /** Marks a collapsed section that still contains invalid fields. */
  invalid?: boolean;
}

export function FormSection({
  id,
  title,
  description,
  headingLevel = 2,
  className,
  children,
  collapsible = false,
  defaultExpanded = true,
  expanded,
  onExpandedChange,
  invalid = false
}: FormSectionProps) {
  const generatedId = useId();
  const baseId = id ?? generatedId;
  const headingId = `${baseId}-title`;
  const descriptionId = description != null && description !== false && description !== "" ? `${baseId}-description` : undefined;
  const [uncontrolledExpanded, setUncontrolledExpanded] = useState(defaultExpanded);
  const isExpanded = expanded ?? uncontrolledExpanded;
  const Heading = headings[headingLevel];

  function toggle() {
    const next = !isExpanded;
    if (expanded === undefined) setUncontrolledExpanded(next);
    onExpandedChange?.(next);
  }

  return (
    <section
      id={id}
      aria-labelledby={headingId}
      data-expanded={collapsible ? String(isExpanded) : undefined}
      data-invalid={invalid ? "true" : undefined}
      className={composeClassNames("grid tw:min-w-0 tw:max-w-full gap-2", className)}
    >
      <div
        style={{
          display: "flex",
          alignItems: "center",
          gap: 8,
          minHeight: 36,
          padding: "4px 8px",
          borderRadius: 6,
          background: "var(--color-secondary, #e8eef6)",
          color: "var(--color-secondary-foreground, #243044)"
        }}
      >
        <Heading data-typography-role="form-section-title" id={headingId} className="tw:m-0 tw:min-w-0 tw:flex-1 tw:font-semibold" style={{ ...formSectionTitleTextStyle, color: "inherit" }}>
          {collapsible ? (
            <button
              type="button"
              aria-expanded={isExpanded}
              aria-controls={`${baseId}-body`}
              onClick={toggle}
              style={{ display: "inline-flex", alignItems: "center", gap: 8, width: "100%", margin: 0, padding: 0, border: 0, background: "transparent", color: "inherit", font: "inherit", textAlign: "left", cursor: "pointer" }}
            >
              <span aria-hidden="true">{isExpanded ? "▾" : "▸"}</span>
              {title}
            </button>
          ) : title}
        </Heading>
        {invalid ? <span data-typography-role="form-error" role="status">Contains invalid fields</span> : null}
      </div>
      {descriptionId !== undefined && (!collapsible || isExpanded) ? (
        <p data-typography-role="form-description" id={descriptionId} className="tw:m-0 tw:max-w-full tw:text-inherit" style={formDescriptionTextStyle}>
          {description}
        </p>
      ) : null}
      {!collapsible || isExpanded ? <div id={`${baseId}-body`}>{children}</div> : null}
    </section>
  );
}
