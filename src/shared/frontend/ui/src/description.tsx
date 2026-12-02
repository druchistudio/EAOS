import React, { useId, type HTMLAttributes } from "react";
import { composeClassNames } from "./form-control";

/** Supplementary field text. Pass `id` when a control points at it with `aria-describedby`. */
export interface DescriptionProps extends HTMLAttributes<HTMLParagraphElement> {
  id?: string;
}

export function Description({ id, className, ...props }: DescriptionProps) {
  const generatedId = useId();
  return (
    <p
      {...props}
      id={id ?? generatedId}
      className={composeClassNames("m-0 max-w-full text-[length:var(--eaos-font-body,1rem)] text-inherit", className)}
    />
  );
}
