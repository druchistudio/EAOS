import React, { useId } from "react";
import type { FieldIssue } from "./form-types";
import { composeClassNames, errorTextStyle } from "./form-control";

/** Text this package can present. Issues contribute `message` only. */
export type ErrorMessageContent = string | FieldIssue | readonly (string | FieldIssue)[];

export interface ErrorMessageProps {
  id?: string;
  /** Rendered in the order supplied. This component does not validate or sort. */
  errors?: ErrorMessageContent;
  className?: string;
}

/** Reads message text and drops empty strings. The input list is not changed. */
export function errorMessages(errors: ErrorMessageContent | undefined): string[] {
  if (errors === undefined) return [];
  const items = typeof errors === "string" || !Array.isArray(errors) ? [errors] : errors;
  return items.map((item) => (typeof item === "string" ? item : item.message)).filter((message) => message.length > 0);
}

/**
 * Presents validation text. The region is polite and atomic, so a repeated
 * render of the same text is not a new announcement. Nothing is rendered,
 * and nothing is announced, when there is no message.
 */
export function ErrorMessage({ id, errors, className }: ErrorMessageProps) {
  const generatedId = useId();
  const messages = errorMessages(errors);
  if (messages.length === 0) return null;
  return (
    <div
      id={id ?? generatedId}
      data-typography-role="form-error"
      aria-live="polite"
      aria-atomic="true"
      className={composeClassNames(
        "tw:m-0 max-w-full text-inherit outline outline-2 outline-offset-2",
        className
      )}
      style={errorTextStyle}
    >
      {messages.length === 1 ? (
        <p className="tw:m-0">
          <span className="tw:font-semibold">Error: </span>
          {messages[0]}
        </p>
      ) : (
        <>
          <p className="tw:m-0 tw:font-semibold">Errors</p>
          <ul className="tw:m-0 tw:list-disc tw:pl-5">
            {messages.map((message, index) => (
              <li key={`${index}:${message}`}>{message}</li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
