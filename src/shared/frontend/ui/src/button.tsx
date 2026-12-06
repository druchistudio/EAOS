import React, { type ButtonHTMLAttributes, type CSSProperties } from "react";
import type { DruChiElementVariant } from "./index";
import { controlRingStyle } from "./form-control";
import { resolveAppliedTreatment, useAppliedComponent } from "./treatment/applied-admin";
import { TreatmentStyles, treatmentStyle, useRenderedTreatment } from "./treatment/host";
import type { TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./treatment/types";

type ButtonSize = "sm" | "md" | "lg";

export interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, "size"> {
  variant?: DruChiElementVariant;
  size?: ButtonSize;
  treatment?: TreatmentDefinition | null;
  treatmentMode?: TreatmentMode;
  treatmentViewport?: TreatmentViewport;
  treatmentPage?: string;
}

const buttonBaseClass =
  "inline-flex items-center justify-center gap-2 whitespace-normal rounded-md transition-colors outline-none focus-visible:ring-2 focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50";

const buttonVariantClass: Record<DruChiElementVariant, string> = {
  default: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-primary/90",
  secondary: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-secondary/80",
  outline: "border border-[var(--eaos-button-border)] bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-accent hover:text-accent-foreground",
  ghost: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] hover:bg-accent hover:text-accent-foreground"
};

const buttonSizeClass: Record<ButtonSize, string> = {
  sm: "min-h-8 rounded-md px-3",
  md: "min-h-9 px-4 py-2",
  lg: "min-h-10 rounded-md px-6"
};

/** Size changes geometry only. Type comes from the `button-text` role variables. */
const buttonRoleStyle: CSSProperties = {
  fontSize: "var(--eaos-button-text-size, 0.875rem)",
  fontWeight: "var(--eaos-button-text-weight, 500)",
  lineHeight: "var(--eaos-button-text-line-height, 1.4)",
  letterSpacing: "var(--eaos-button-text-letter-spacing, 0em)",
  fontFamily: "var(--eaos-button-text-family, inherit)",
  textTransform: "var(--eaos-button-text-transform, none)" as CSSProperties["textTransform"],
  fontStyle: "var(--eaos-button-text-style, normal)"
};

const buttonVariantStyle: Record<DruChiElementVariant, CSSProperties> = {
  default: {
    "--eaos-button-background": "var(--color-primary)",
    "--eaos-button-foreground": "var(--color-primary-foreground)"
  } as CSSProperties,
  secondary: {
    "--eaos-button-background": "var(--color-secondary)",
    "--eaos-button-foreground": "var(--color-secondary-foreground)"
  } as CSSProperties,
  outline: {
    "--eaos-button-background": "var(--color-background)",
    "--eaos-button-foreground": "inherit",
    "--eaos-button-border": "var(--color-input)"
  } as CSSProperties,
  ghost: {
    "--eaos-button-background": "transparent",
    "--eaos-button-foreground": "inherit"
  } as CSSProperties
};

function composeClassNames(...parts: Array<string | undefined>): string {
  return parts.filter((part) => part !== undefined && part.trim().length > 0).join(" ");
}

export function Button({
  variant = "default",
  size = "md",
  type = "button",
  className,
  style,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage,
  ...props
}: ButtonProps) {
  const applied = useAppliedComponent("button");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "button", effective.mode, treatmentViewport, effective.page);
  const buttonStyle: CSSProperties = {
    ...buttonRoleStyle,
    ...buttonVariantStyle[variant],
    ...controlRingStyle,
    ...(rendered ? treatmentStyle(rendered.variables) : {}),
    ...style
  };
  const button = (
    <button
      type={type}
      data-variant={variant}
      data-size={size}
      data-vt={rendered?.scope}
      className={composeClassNames(buttonBaseClass, buttonVariantClass[variant], buttonSizeClass[size], className)}
      style={buttonStyle}
      {...props}
    />
  );
  if (!rendered) return button;
  return (
    <>
      <TreatmentStyles />
      {button}
    </>
  );
}
