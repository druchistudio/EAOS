import type { AriaAttributes, CSSProperties } from "react";
import type { FieldBinding } from "./form-state";
import { TYPOGRAPHY_THEME_ROLE_MAP, type TypographyRoleId } from "./typography";

export function composeClassNames(...parts: Array<string | undefined>): string {
  return parts.filter((part) => part !== undefined && part.trim().length > 0).join(" ");
}

/**
 * Resolved role metrics. Size falls back to the primary-content body variable when the
 * role is not published. Other metrics have no fallback: a missing variable drops the
 * declaration so an existing class or inherited value remains.
 */
export function roleTextStyle(roleId: string, semanticRoleId?: TypographyRoleId): CSSProperties {
  const prefix = `--eaos-role-${roleId}`;
  const semantic = semanticRoleId ?? Object.entries(TYPOGRAPHY_THEME_ROLE_MAP).find(([, themeRole]) => themeRole === roleId)?.[0];
  const semanticPrefix = semantic ? `--eaos-typography-${semantic}` : null;
  const metric = (name: string, fallback: string) => semanticPrefix
    ? `var(${semanticPrefix}-user-${name},var(${semanticPrefix}-default-${name},var(${prefix}-${name === "size" ? "size" : name === "weight" ? "weight" : name === "line-height" ? "line-height" : name === "spacing" ? "spacing" : name},${fallback})))`
    : `var(${prefix}-${name},${fallback})`;
  return {
    fontSize: metric("size", "var(--eaos-font-body, 1rem)"),
    fontFamily: `var(${prefix}-family,inherit)`,
    fontWeight: metric("weight", "inherit"),
    lineHeight: metric("line-height", "inherit"),
    letterSpacing: metric("spacing", "normal"),
    textTransform: metric("transform", "none") as CSSProperties["textTransform"],
    fontStyle: metric("style", "normal")
  };
}

export const inputTextStyle = roleTextStyle("input-text", "form-value");
export const labelTextStyle = roleTextStyle("form-label-text", "form-label");
export const helperTextStyle = roleTextStyle("helper-text", "form-helper");
export const errorTextStyle = roleTextStyle("helper-text", "form-error");
export const sectionHeaderTextStyle = roleTextStyle("section-header-text", "section-title");
export const formSectionTitleTextStyle = roleTextStyle("section-header-text", "form-section-title");
export const sectionDescriptionTextStyle = roleTextStyle("section-description-text", "section-description");
export const formDescriptionTextStyle = roleTextStyle("page-description-text", "form-description");
export const navigationTextStyle = roleTextStyle("navigation-text", "sidebar-label");
export const tabTextStyle = roleTextStyle("tab-text", "tab-label");
export const captionTextStyle = roleTextStyle("caption-text", "caption");
export const tableHeaderTextStyle = roleTextStyle("table-header-text", "data-table-header");
export const tableCellTextStyle = roleTextStyle("table-cell-text", "data-table-cell");
export const primaryContentTextStyle = roleTextStyle("primary-content-text", "body");

/** Button text follows the role variables, then the provider's button-text aliases. */
export const buttonTextStyle: CSSProperties = {
  fontSize: "var(--eaos-typography-button-label-user-size, var(--eaos-typography-button-label-default-size, var(--eaos-role-button-text-size, var(--eaos-button-text-size, 0.875rem))))",
  fontFamily: "var(--eaos-role-button-text-family, var(--eaos-button-text-family, inherit))",
  fontWeight: "var(--eaos-typography-button-label-default-weight, var(--eaos-role-button-text-weight, var(--eaos-button-text-weight, 500)))",
  lineHeight: "var(--eaos-typography-button-label-default-line-height, var(--eaos-role-button-text-line-height, var(--eaos-button-text-line-height, 1.4)))",
  letterSpacing: "var(--eaos-typography-button-label-default-spacing, var(--eaos-role-button-text-spacing, var(--eaos-button-text-letter-spacing, 0em)))",
  textTransform: "var(--eaos-typography-button-label-default-transform, var(--eaos-role-button-text-transform, var(--eaos-button-text-transform, none)))" as CSSProperties["textTransform"],
  fontStyle: "var(--eaos-role-button-text-style, var(--eaos-button-text-style, normal))"
};

/**
 * Text entry controls. The border uses muted foreground so the control is visible
 * before focus. `#d5deea` on white is below the 3:1 boundary target, so the
 * component border does not use that token as the resting stroke.
 *
 * Focus uses a 2px `--color-focus` border (no outer ring / focus box-shadow).
 * Both `:focus` and `:focus-visible` apply so pointer and keyboard focus are
 * equally visible. Padding shrinks by 1px per side when the border thickens so
 * outer dimensions stay stable under `box-border`. Error and success borders
 * stay authoritative while focused. Choice controls keep a ring treatment.
 */
export const textControlClass =
  "box-border w-full min-w-0 max-w-full rounded-md border border-solid border-[var(--color-muted-foreground,#334155)] px-3 py-2 shadow-sm outline-none transition-[border-color,border-width,padding] placeholder:text-[var(--color-placeholder-foreground,#475569)] placeholder:opacity-100 focus:border-2 focus:border-[var(--color-focus,#2563eb)] focus:px-[11px] focus:py-[7px] focus-visible:border-2 focus-visible:border-[var(--color-focus,#2563eb)] focus-visible:px-[11px] focus-visible:py-[7px] disabled:cursor-not-allowed disabled:focus:border disabled:focus:border-[var(--color-muted-foreground,#334155)] disabled:focus:px-3 disabled:focus:py-2 disabled:focus-visible:border disabled:focus-visible:border-[var(--color-muted-foreground,#334155)] disabled:focus-visible:px-3 disabled:focus-visible:py-2 read-only:bg-[var(--color-secondary,#e8eef6)] aria-invalid:border-[var(--color-danger,#dc2626)] aria-invalid:focus:border-2 aria-invalid:focus:border-[var(--color-danger,#dc2626)] aria-invalid:focus-visible:border-2 aria-invalid:focus-visible:border-[var(--color-danger,#dc2626)] data-[success=true]:border-[var(--color-success,#117335)] data-[success=true]:focus:border-2 data-[success=true]:focus:border-[var(--color-success,#117335)] data-[success=true]:focus-visible:border-2 data-[success=true]:focus-visible:border-[var(--color-success,#117335)]";

/**
 * Shared surface metrics for text entry controls. Border width and color live on
 * `textControlClass` so focus can thicken to 2px without fighting an inline
 * `borderWidth`. Do not set `borderWidth` here.
 */
export const controlSurfaceStyle: CSSProperties = {
  borderStyle: "solid",
  background: "var(--color-surface, #ffffff)",
  color: "var(--color-foreground, #111111)",
  borderRadius: "6px",
  minHeight: "36px"
};

/** Checkbox and radio. Focus uses a ring because these controls are not a conventional bordered field. */
export const choiceControlClass =
  "size-4 shrink-0 rounded border border-solid border-[var(--color-muted-foreground,#334155)] bg-[var(--color-surface,#ffffff)] text-primary accent-primary outline-none focus-visible:ring-2 focus-visible:ring-offset-2 disabled:cursor-not-allowed aria-invalid:outline aria-invalid:outline-2";

/** Switch track. Same ring focus treatment as other choice controls. */
export const switchControlClass =
  "h-6 w-11 shrink-0 appearance-none rounded-full border border-solid border-[var(--color-muted-foreground,#334155)] bg-[var(--color-surface,#ffffff)] outline-none transition-colors focus-visible:ring-2 focus-visible:ring-offset-2 checked:bg-primary disabled:cursor-not-allowed aria-invalid:outline aria-invalid:outline-2";

/** Ring color for choice controls and buttons that still use `focus-visible:ring-*`. */
export const controlRingStyle = { "--tw-ring-color": "var(--color-focus, currentColor)" } as CSSProperties;

/**
 * Explicit `value` wins. A binding contributes its snapshot only when the caller
 * omits `value`. Non-strings are not coerced; they become an empty string.
 */
export function textFromBinding(binding: FieldBinding | undefined, value: string | undefined): string {
  if (value !== undefined) return value;
  return typeof binding?.value === "string" ? binding.value : "";
}

/**
 * Explicit `value` wins. Only a boolean `true` from the binding checks the control.
 * Other binding values, including the string `"true"`, stay unchecked.
 */
export function booleanFromBinding(binding: FieldBinding | undefined, value: boolean | undefined): boolean {
  if (value !== undefined) return value;
  return binding?.value === true;
}

/** Keeps the first occurrence of each id. Later duplicates are dropped. */
export function joinIds(...ids: Array<string | undefined>): string | undefined {
  const seen = new Set<string>();
  const joined: string[] = [];
  for (const id of ids) {
    if (id === undefined) continue;
    for (const part of id.split(/\s+/)) {
      if (part.length === 0 || seen.has(part)) continue;
      seen.add(part);
      joined.push(part);
    }
  }
  return joined.length > 0 ? joined.join(" ") : undefined;
}

export function ariaInvalid(invalid: boolean | undefined, supplied: AriaAttributes["aria-invalid"]): AriaAttributes["aria-invalid"] {
  if (invalid === true || supplied === true || supplied === "true") return true;
  return supplied;
}

export function isMarkedInvalid(invalid: boolean | undefined, supplied: AriaAttributes["aria-invalid"]): boolean {
  return invalid === true || supplied === true || supplied === "true";
}
