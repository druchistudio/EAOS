import type { CSSProperties } from "react";

/** Visible form text uses the `form-label-text` role variables. */
export const formLabelTextStyle: CSSProperties = {
  fontSize: "var(--eaos-role-form-label-text-size, var(--eaos-font-body, 1rem))",
  fontFamily: "var(--eaos-role-form-label-text-family)",
  fontWeight: "var(--eaos-role-form-label-text-weight)",
  lineHeight: "var(--eaos-role-form-label-text-line-height)",
  letterSpacing: "var(--eaos-role-form-label-text-spacing)",
  textTransform: "var(--eaos-role-form-label-text-transform)" as CSSProperties["textTransform"],
  fontStyle: "var(--eaos-role-form-label-text-style)"
};
