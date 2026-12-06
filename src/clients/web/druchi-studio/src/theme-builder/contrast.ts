import { parseHex } from "./color";

export interface ContrastResult {
  readonly ratio: number;
  readonly normalText: "Pass" | "Fail";
  readonly largeText: "Pass" | "Fail";
  readonly nonText: "Pass" | "Fail";
  readonly recommendation: string;
}

/** WCAG 2.2 relative-luminance ratio. This is a calculator, not a conformance claim. */
export function contrastRatio(foreground: string, background: string): ContrastResult | null {
  const fg = parseHex(foreground);
  const bg = parseHex(background);
  if (!fg || !bg) return null;
  const lighter = Math.max(luminance(fg), luminance(bg));
  const darker = Math.min(luminance(fg), luminance(bg));
  const ratio = Math.round(((lighter + 0.05) / (darker + 0.05)) * 100) / 100;
  const normalText = ratio >= 4.5 ? "Pass" : "Fail";
  return {
    ratio,
    normalText,
    largeText: ratio >= 3 ? "Pass" : "Fail",
    nonText: ratio >= 3 ? "Pass" : "Fail",
    recommendation: normalText === "Pass"
      ? "No change suggested."
      : "Increase the lightness difference between this pair. This calculator does not replace either color."
  };
}

function luminance(rgb: { r: number; g: number; b: number }): number {
  const channel = (value: number) => {
    const srgb = value / 255;
    return srgb <= 0.04045 ? srgb / 12.92 : ((srgb + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(rgb.r) + 0.7152 * channel(rgb.g) + 0.0722 * channel(rgb.b);
}
