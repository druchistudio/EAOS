import React, { type SelectHTMLAttributes } from "react";
import { resolveAppliedTreatment, useAppliedComponent } from "./treatment/applied-admin";
import { TreatmentStyles, treatmentStyle, useRenderedTreatment } from "./treatment/host";
import type { TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./treatment/types";
import type { FieldBinding } from "./form-state";
import {
  ariaInvalid,
  composeClassNames,
  controlRingStyle,
  controlSurfaceStyle,
  inputTextStyle,
  isMarkedInvalid,
  joinIds,
  textControlClass,
  textFromBinding
} from "./form-control";

/**
 * Native single select. Option and optgroup children keep their string values.
 * The selected value is that string, not a coerced application type.
 */
export interface SelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, "value" | "onChange" | "multiple"> {
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  pending?: boolean;
  treatment?: TreatmentDefinition | null;
  treatmentMode?: TreatmentMode;
  treatmentViewport?: TreatmentViewport;
  treatmentPage?: string;
}

export function Select({
  value,
  onValueChange,
  binding,
  invalid,
  describedBy,
  pending = false,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage,
  className,
  style,
  name,
  onBlur,
  children,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  ...props
}: SelectProps) {
  const applied = useAppliedComponent("form");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "form", effective.mode, treatmentViewport, effective.page);
  const control = (
    <select
      data-typography-role="form-value"
      {...props}
      name={name ?? binding?.name}
      value={textFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-pending={pending ? "true" : undefined}
      data-vt={rendered?.scope}
      aria-invalid={ariaInvalid(invalid, suppliedInvalid)}
      aria-describedby={joinIds(describedBy, suppliedDescribedBy)}
      aria-busy={pending ? true : suppliedBusy}
      className={composeClassNames(textControlClass, className)}
      style={{ ...inputTextStyle, ...controlSurfaceStyle, ...controlRingStyle, ...(rendered ? treatmentStyle(rendered.variables) : {}), ...style, ...inputTextStyle }}
      onChange={(event) => {
        const next = event.currentTarget.value;
        onValueChange?.(next);
        binding?.onValueChange(next);
      }}
      onBlur={(event) => {
        onBlur?.(event);
        binding?.onBlur();
      }}
    >
      {children}
    </select>
  );
  if (!rendered) return control;
  return (
    <>
      <TreatmentStyles />
      {control}
    </>
  );
}
