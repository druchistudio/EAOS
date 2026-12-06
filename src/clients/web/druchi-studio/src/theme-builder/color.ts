import { SHADE_KEYS } from "@eaos/design-tokens";

type ShadeKey = (typeof SHADE_KEYS)[number];

export interface Rgb {
  readonly r: number;
  readonly g: number;
  readonly b: number;
}

export interface Hsl {
  readonly h: number;
  readonly s: number;
  readonly l: number;
}

const HEX = /^#([0-9a-f]{6})$/;

export function parseHex(value: string): Rgb | null {
  const match = HEX.exec(value.trim().toLowerCase());
  if (!match) return null;
  const hex = match[1];
  return {
    r: Number.parseInt(hex.slice(0, 2), 16),
    g: Number.parseInt(hex.slice(2, 4), 16),
    b: Number.parseInt(hex.slice(4, 6), 16)
  };
}

export function formatHex(rgb: Rgb): string {
  return `#${channel(rgb.r)}${channel(rgb.g)}${channel(rgb.b)}`;
}

export function rgbToHsl(rgb: Rgb): Hsl {
  const r = rgb.r / 255;
  const g = rgb.g / 255;
  const b = rgb.b / 255;
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const delta = max - min;
  const l = (max + min) / 2;
  if (delta === 0) return { h: 0, s: 0, l: round(l * 100) };
  const s = delta / (1 - Math.abs(2 * l - 1));
  let h = 0;
  if (max === r) h = ((g - b) / delta) % 6;
  else if (max === g) h = (b - r) / delta + 2;
  else h = (r - g) / delta + 4;
  return { h: round(h * 60 < 0 ? h * 60 + 360 : h * 60), s: round(s * 100), l: round(l * 100) };
}

export function hslToRgb(hsl: Hsl): Rgb {
  const h = ((hsl.h % 360) + 360) % 360;
  const s = clamp(hsl.s, 0, 100) / 100;
  const l = clamp(hsl.l, 0, 100) / 100;
  const c = (1 - Math.abs(2 * l - 1)) * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = l - c / 2;
  const [r, g, b] = hueRgb(h, c, x);
  return { r: Math.round((r + m) * 255), g: Math.round((g + m) * 255), b: Math.round((b + m) * 255) };
}

const WHITE: Rgb = { r: 255, g: 255, b: 255 };
const BLACK: Rgb = { r: 0, g: 0, b: 0 };

/**
 * Linear sRGB mix amounts for one palette family.
 * `toward: "base"` keeps the normalized input. White and black are the only other endpoints.
 * These amounts are the algorithm. Do not retune them without replacing the locked output test.
 */
export const SHADE_MIX: readonly { shade: ShadeKey; toward: "white" | "black" | "base"; amount: number }[] = [
  { shade: "50", toward: "white", amount: 0.92 },
  { shade: "100", toward: "white", amount: 0.84 },
  { shade: "200", toward: "white", amount: 0.68 },
  { shade: "300", toward: "white", amount: 0.48 },
  { shade: "400", toward: "white", amount: 0.24 },
  { shade: "500", toward: "base", amount: 0 },
  { shade: "600", toward: "black", amount: 0.12 },
  { shade: "700", toward: "black", amount: 0.28 },
  { shade: "800", toward: "black", amount: 0.46 },
  { shade: "900", toward: "black", amount: 0.64 }
];

/**
 * Default status borders use this same 0.28 factor, mixed toward the chosen foreground.
 * It is separate from shade 700 so a future shade change does not move status borders.
 */
export const STATUS_BORDER_MIX = 0.28;

/**
 * Builds the ten shades 50–900 from one base color.
 *
 * 1. Normalization: trim and lowercase. The only accepted form is `#` plus six hex digits.
 * 2. Color space: 8-bit sRGB channels. Channels are not converted to linear light, HSL, HSV, OKLCH, or Lab.
 * 3. Lightening: each channel is `round(base + (255 - base) * amount)`.
 * 4. Darkening: each channel is `round(base + (0 - base) * amount)`.
 * 5. Amounts are `SHADE_MIX`. Shade 500 uses amount 0, so it is the normalized base.
 * 6. Output is lowercase `#rrggbb`.
 * 7. Rounding is `Math.round` on each channel, then clamp to 0–255.
 * 8. Invalid input returns null. The caller must leave the stored palette unchanged.
 * 9. Locked shades are not applied here. `applyShadeFamily` keeps a locked shade unless overwrite is true.
 * 10. Semantic colors that reference a palette shade resolve after the family is stored. Explicit hex semantic colors are not rewritten.
 */
export function generateShadeFamily(base: string): Record<ShadeKey, string> | null {
  const rgb = parseHex(base);
  if (!rgb) return null;
  const family = {} as Record<ShadeKey, string>;
  for (const step of SHADE_MIX) {
    const target = step.toward === "white" ? WHITE : step.toward === "black" ? BLACK : rgb;
    family[step.shade] = formatHex(mix(rgb, target, step.amount));
  }
  return family;
}

/** Mixes two `#rrggbb` colors in 8-bit sRGB. Returns null when either input is invalid. */
export function mixHex(from: string, to: string, amount: number): string | null {
  const start = parseHex(from);
  const end = parseHex(to);
  if (!start || !end) return null;
  return formatHex(mix(start, end, amount));
}

export function applyShadeFamily(
  current: Record<ShadeKey, string>,
  next: Record<ShadeKey, string>,
  locked: ReadonlySet<ShadeKey>,
  overwrite: boolean
): Record<ShadeKey, string> {
  return Object.fromEntries(
    SHADE_KEYS.map((shade) => [shade, !overwrite && locked.has(shade) ? current[shade] : next[shade]])
  ) as Record<ShadeKey, string>;
}

function mix(from: Rgb, to: Rgb, amount: number): Rgb {
  return {
    r: Math.round(from.r + (to.r - from.r) * amount),
    g: Math.round(from.g + (to.g - from.g) * amount),
    b: Math.round(from.b + (to.b - from.b) * amount)
  };
}

function hueRgb(h: number, c: number, x: number): [number, number, number] {
  if (h < 60) return [c, x, 0];
  if (h < 120) return [x, c, 0];
  if (h < 180) return [0, c, x];
  if (h < 240) return [0, x, c];
  if (h < 300) return [x, 0, c];
  return [c, 0, x];
}

function channel(value: number): string {
  return clamp(Math.round(value), 0, 255).toString(16).padStart(2, "0");
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

function round(value: number): number {
  return Math.round(value * 10) / 10;
}
