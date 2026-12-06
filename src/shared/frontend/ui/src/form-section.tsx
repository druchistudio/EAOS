import React, { useId, type ReactNode } from "react";
import { composeClassNames, sectionDescriptionTextStyle, sectionHeaderTextStyle } from "./form-control";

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
}

export function FormSection({ id, title, description, headingLevel = 2, className, children }: FormSectionProps) {
  const generatedId = useId();
  const baseId = id ?? generatedId;
  const headingId = `${baseId}-title`;
  const descriptionId = description != null && description !== false && description !== "" ? `${baseId}-description` : undefined;
  const Heading = headings[headingLevel];
  return (
    <section id={id} aria-labelledby={headingId} className={composeClassNames("grid min-w-0 max-w-full gap-2", className)}>
      <Heading id={headingId} className="m-0 font-semibold text-inherit" style={sectionHeaderTextStyle}>
        {title}
      </Heading>
      {descriptionId !== undefined ? (
        <p id={descriptionId} className="m-0 max-w-full text-inherit" style={sectionDescriptionTextStyle}>
          {description}
        </p>
      ) : null}
      {children}
    </section>
  );
}
