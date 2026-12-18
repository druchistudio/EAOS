import React, { type ButtonHTMLAttributes, type CSSProperties } from "react";
import type { DruChiElementVariant } from "./index";
import { controlRingStyle } from "./form-control";
import { resolveAppliedTreatment, useAppliedComponent } from "./treatment/applied-admin";
import { TreatmentStyles, treatmentStyle, useRenderedTreatment } from "./treatment/host";
import type { TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./treatment/types";

type ButtonSize = "sm" | "md" | "lg";

export type ButtonAction =
  | "save"
  | "save-and-close"
  | "save-and-new"
  | "close"
  | "cancel"
  | "delete"
  | "add"
  | "edit"
  | "secondary";

const actionVariant: Record<ButtonAction, DruChiElementVariant> = {
  save: "success",
  "save-and-close": "success",
  "save-and-new": "success",
  close: "danger",
  cancel: "danger",
  delete: "danger",
  add: "default",
  edit: "default",
  secondary: "secondary"
};

export interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, "size"> {
  variant?: DruChiElementVariant;
  /** Semantic action color. When set, it selects the variant. */
  action?: ButtonAction;
  size?: ButtonSize;
  loading?: boolean;
  treatment?: TreatmentDefinition | null;
  treatmentMode?: TreatmentMode;
  treatmentViewport?: TreatmentViewport;
  treatmentPage?: string;
}

const buttonBaseClass =
  "inline-flex items-center justify-center gap-2 whitespace-normal rounded-md border border-solid shadow-sm transition-colors outline-none focus-visible:ring-2 focus-visible:ring-offset-2 active:brightness-95 disabled:pointer-events-none";

const buttonVariantClass: Record<DruChiElementVariant, string> = {
  default: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-primary/90",
  secondary: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-secondary/80",
  outline: "border border-[var(--eaos-button-border)] bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-accent hover:text-accent-foreground",
  ghost: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] hover:bg-accent hover:text-accent-foreground",
  success: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-[color-mix(in_srgb,var(--color-success)_85%,black)] active:bg-[color-mix(in_srgb,var(--color-success)_75%,black)]",
  danger: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-[color-mix(in_srgb,var(--color-danger)_85%,black)] active:bg-[color-mix(in_srgb,var(--color-danger)_75%,black)]",
  info: "bg-[var(--eaos-button-background)] text-[var(--eaos-button-foreground)] shadow-sm hover:bg-[color-mix(in_srgb,var(--eaos-button-background)_85%,black)] active:bg-[color-mix(in_srgb,var(--eaos-button-background)_75%,black)]"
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
    "--eaos-button-foreground": "var(--color-primary-foreground)",
    "--eaos-button-border": "var(--color-primary)"
  } as CSSProperties,
  secondary: {
    "--eaos-button-background": "var(--color-secondary)",
    "--eaos-button-foreground": "var(--color-secondary-foreground)",
    "--eaos-button-border": "var(--color-secondary-foreground)"
  } as CSSProperties,
  outline: {
    "--eaos-button-background": "var(--color-background)",
    "--eaos-button-foreground": "inherit",
    "--eaos-button-border": "var(--color-input)"
  } as CSSProperties,
  ghost: {
    "--eaos-button-background": "transparent",
    "--eaos-button-foreground": "inherit",
    "--eaos-button-border": "var(--color-input)"
  } as CSSProperties,
  success: {
    "--eaos-button-background": "var(--color-success)",
    "--eaos-button-foreground": "var(--color-success-foreground)",
    "--eaos-button-border": "var(--color-success)"
  } as CSSProperties,
  danger: {
    "--eaos-button-background": "var(--color-danger)",
    "--eaos-button-foreground": "var(--color-danger-foreground)",
    "--eaos-button-border": "var(--color-danger)"
  } as CSSProperties,
  info: {
    "--eaos-button-background": "var(--color-info, #4d53cc)",
    "--eaos-button-foreground": "var(--color-info-foreground, #ffffff)",
    "--eaos-button-border": "var(--color-info-border, #7f83da)"
  } as CSSProperties
};

function composeClassNames(...parts: Array<string | undefined>): string {
  return parts.filter((part) => part !== undefined && part.trim().length > 0).join(" ");
}

export function Button({
  variant = "default",
  action,
  size = "md",
  type = "button",
  loading = false,
  className,
  style,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage,
  disabled,
  title,
  children,
  ...props
}: ButtonProps) {
  const resolvedVariant = action ? actionVariant[action] : variant;
  const applied = useAppliedComponent("button");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "button", effective.mode, treatmentViewport, effective.page);
  const accessibleName = props["aria-label"];
  const iconOnly = typeof children !== "string" && typeof accessibleName === "string";
  const buttonStyle: CSSProperties = {
    ...buttonRoleStyle,
    ...buttonVariantStyle[resolvedVariant],
    ...controlRingStyle,
    borderRadius: "6px",
    ...(disabled || loading ? { cursor: "not-allowed" } : {}),
    ...(rendered ? treatmentStyle(rendered.variables) : {}),
    ...style
  };
  const button = (
    <button
      {...props}
      type={type}
      data-variant={resolvedVariant}
      data-action={action}
      data-size={size}
      data-loading={loading ? "true" : undefined}
      data-vt={rendered?.scope}
      className={composeClassNames(buttonBaseClass, buttonVariantClass[resolvedVariant], buttonSizeClass[size], "border-[var(--eaos-button-border,var(--color-input))]", className)}
      style={buttonStyle}
      disabled={disabled || loading}
      aria-busy={loading ? true : props["aria-busy"]}
      title={title ?? (iconOnly ? accessibleName : undefined)}
    >
      {loading ? <span aria-hidden="true">…</span> : null}
      {children}
    </button>
  );
  if (!rendered) return button;
  return (
    <>
      <TreatmentStyles />
      {button}
    </>
  );
}
