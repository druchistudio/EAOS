import React from "react";
import { composeClassNames } from "./form-control";

/** Visible required mark. The caller decides whether the field is required. */
export interface RequiredIndicatorProps {
  className?: string;
}

/**
 * Shows a required field with a mark and the word "required".
 * The word is available to assistive technology. The mark is not a color.
 */
export function RequiredIndicator({ className }: RequiredIndicatorProps) {
  return (
    <span className={composeClassNames("inline-flex items-baseline gap-1", className)}>
      <span aria-hidden="true">*</span>
      <span className="tw:sr-only"> required</span>
    </span>
  );
}
