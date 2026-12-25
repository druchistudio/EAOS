import React, { useEffect, useRef, useState, type ReactNode } from "react";
import type { FieldPath } from "./form-types";
import type { UseFormStateResult } from "./form-state";
import { captionTextStyle, composeClassNames, navigationTextStyle, sectionDescriptionTextStyle, sectionHeaderTextStyle } from "./form-control";

export type FormWizardStatus = "current" | "completed" | "invalid" | "disabled" | "upcoming";

export interface FormWizardStep {
  id: string;
  label: ReactNode;
  description?: ReactNode;
  /** Validated before moving forward. Omitted means the step does not block navigation. */
  fields?: readonly FieldPath[];
  disabled?: boolean;
}

/** Local step navigation. Values stay in the form instance passed by the caller. */
export interface FormWizardApi {
  readonly index: number;
  readonly step: FormWizardStep;
  readonly isFirst: boolean;
  readonly isLast: boolean;
  next: () => Promise<boolean>;
  previous: () => boolean;
  goTo: (index: number) => Promise<boolean>;
}

export interface FormWizardProps<TValues extends Record<string, unknown>> {
  form: UseFormStateResult<TValues>;
  steps: readonly FormWizardStep[];
  className?: string;
  children: (wizard: FormWizardApi) => ReactNode;
}

const statusText: Readonly<Record<FormWizardStatus, string>> = {
  current: "Current",
  completed: "Completed",
  invalid: "Invalid",
  disabled: "Disabled",
  upcoming: "Not started"
};

function statusFor(index: number, current: number, step: FormWizardStep, blocked: boolean): FormWizardStatus {
  if (step.disabled === true) return "disabled";
  if (index === current) return blocked ? "invalid" : "current";
  if (index < current) return "completed";
  return "upcoming";
}

export function FormWizard<TValues extends Record<string, unknown>>({
  form,
  steps,
  className,
  children
}: FormWizardProps<TValues>) {
  const [index, setIndex] = useState(0);
  const [blocked, setBlocked] = useState(false);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const shouldFocus = useRef(false);
  const step = steps[index];
  const isFirst = index === 0;
  const isLast = steps.length === 0 || index === steps.length - 1;

  useEffect(() => {
    if (!shouldFocus.current) return;
    shouldFocus.current = false;
    headingRef.current?.focus();
  }, [index]);

  if (step === undefined) return null;

  const moveTo = (target: number) => {
    shouldFocus.current = true;
    setBlocked(false);
    setIndex(target);
  };

  const guardForward = async (): Promise<boolean> => {
    const fields = step.fields;
    if (fields === undefined || fields.length === 0) return true;
    const accepted = await form.validateFields(fields);
    if (!accepted) setBlocked(true);
    return accepted;
  };

  const api: FormWizardApi = {
    index,
    step,
    isFirst,
    isLast,
    next: async () => {
      const target = index + 1;
      const following = steps[target];
      if (following === undefined || following.disabled === true) return false;
      if (!(await guardForward())) return false;
      moveTo(target);
      return true;
    },
    previous: () => {
      const target = index - 1;
      const preceding = steps[target];
      if (preceding === undefined || preceding.disabled === true) return false;
      moveTo(target);
      return true;
    },
    goTo: async (target) => {
      if (!Number.isInteger(target) || target < 0 || target >= steps.length || steps[target]?.disabled === true) return false;
      if (target === index) return true;
      if (target > index && !(await guardForward())) return false;
      moveTo(target);
      return true;
    }
  };

  return (
    <div className={composeClassNames("grid min-w-0 max-w-full gap-3", className)}>
      <ol aria-label="Progress" className="m-0 grid list-decimal gap-1 pl-5">
        {steps.map((entry, entryIndex) => {
          const status = statusFor(entryIndex, index, entry, blocked);
          return (
            <li key={entry.id} aria-current={entryIndex === index ? "step" : undefined} data-status={status}>
              <button
                type="button"
                disabled={entry.disabled === true}
                className={composeClassNames(
                  "text-inherit",
                  status === "invalid" ? "outline outline-2 outline-offset-2" : undefined
                )}
                style={navigationTextStyle}
                onClick={() => {
                  void api.goTo(entryIndex);
                }}
              >
                {entry.label}
              </button>
              <span data-typography-role="caption" className="text-inherit" style={captionTextStyle}> {statusText[status]}</span>
            </li>
          );
        })}
      </ol>
      <div className="grid gap-2">
        <h2 data-typography-role="section-title" ref={headingRef} tabIndex={-1} className="m-0 font-semibold text-inherit focus:outline focus:outline-2" style={sectionHeaderTextStyle}>
          {step.label}
        </h2>
        {step.description != null && step.description !== "" ? (
          <p data-typography-role="section-description" className="m-0 text-inherit" style={sectionDescriptionTextStyle}>{step.description}</p>
        ) : null}
        {children(api)}
      </div>
      <div className="flex gap-2">
        <button data-typography-role="button-label" type="button" disabled={isFirst || steps[index - 1]?.disabled === true} onClick={() => void api.previous()}>
          Previous
        </button>
        <button data-typography-role="button-label" type="button" disabled={isLast || steps[index + 1]?.disabled === true} onClick={() => void api.next()}>
          Next
        </button>
      </div>
    </div>
  );
}
