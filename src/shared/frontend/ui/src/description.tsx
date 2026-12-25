import React, { useId, type HTMLAttributes } from "react";
import { composeClassNames, helperTextStyle } from "./form-control";

/** Supplementary field text. Pass `id` when a control points at it with `aria-describedby`. */
export interface DescriptionProps extends HTMLAttributes<HTMLParagraphElement> {
  id?: string;
}

export function Description({ id, className, style, ...props }: DescriptionProps) {
  const generatedId = useId();
  return (
    <p
      {...props}
      id={id ?? generatedId}
      data-typography-role="form-helper"
      className={composeClassNames("m-0 max-w-full text-inherit", className)}
      style={{ ...style, ...helperTextStyle }}
    />
  );
}
