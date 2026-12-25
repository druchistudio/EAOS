import React, { type InputHTMLAttributes } from "react";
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

export type InputType = "text" | "email" | "password" | "number" | "tel" | "url" | "search";

/**
 * Text input. `value` and `onValueChange` use the native string, including for
 * `type="number"`. This control does not convert that string to a number.
 */
export interface InputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange"> {
  type?: InputType;
  value?: string;
  onValueChange?: (value: string) => void;
  /** Snapshot from `useFormState().register`. Explicit `value` wins. */
  binding?: FieldBinding;
  invalid?: boolean;
  describedBy?: string;
  /** Mirrors `FieldState.pending` for a later message. This control does not validate. */
  pending?: boolean;
  /** Draws the success border. This control does not validate. */
  success?: boolean;
  treatment?: TreatmentDefinition | null;
  treatmentMode?: TreatmentMode;
  treatmentViewport?: TreatmentViewport;
  treatmentPage?: string;
}

export function Input({
  type = "text",
  value,
  onValueChange,
  binding,
  invalid,
  describedBy,
  pending = false,
  success = false,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage,
  className,
  style,
  name,
  onBlur,
  "aria-invalid": suppliedInvalid,
  "aria-describedby": suppliedDescribedBy,
  "aria-busy": suppliedBusy,
  ...props
}: InputProps) {
  const applied = useAppliedComponent("form");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "form", effective.mode, treatmentViewport, effective.page);
  const control = (
    <input
      {...props}
      type={type}
      data-typography-role="form-value"
      data-typography-placeholder="form-placeholder"
      name={name ?? binding?.name}
      value={textFromBinding(binding, value)}
      data-invalid={isMarkedInvalid(invalid, suppliedInvalid) ? "true" : undefined}
      data-success={success ? "true" : undefined}
      data-readonly={props.readOnly ? "true" : undefined}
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
    />
  );
  if (!rendered) return control;
  return (
    <>
      <TreatmentStyles />
      {control}
    </>
  );
}
