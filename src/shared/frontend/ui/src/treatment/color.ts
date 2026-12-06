const HEX = /^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/;
const RGB = /^rgba?\(\s*(\d{1,3})\s*,\s*(\d{1,3})\s*,\s*(\d{1,3})(?:\s*,\s*(0|1|0?\.\d+))?\s*\)$/;
const UNSAFE = /[;{}\\]|url\s*\(|expression\s*\(|javascript\s*:|@import|\/\*|\*\/|<|>/i;

export interface Rgba {
  readonly r: number;
  readonly g: number;
  readonly b: number;
  readonly a: number;
}

export function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

export function isUnsafe(value: string): boolean {
  return UNSAFE.test(value);
}

export function parseColor(input: string): Rgba | null {
  if (typeof input !== "string" || input.length > 48 || isUnsafe(input)) return null;
  const trimmed = input.trim();
  if (HEX.test(trimmed)) {
    let hex = trimmed.slice(1);
    if (hex.length === 3) hex = hex.split("").map((channel) => channel + channel).join("");
    const r = Number.parseInt(hex.slice(0, 2), 16);
    const g = Number.parseInt(hex.slice(2, 4), 16);
    const b = Number.parseInt(hex.slice(4, 6), 16);
    const a = hex.length === 8 ? Number.parseInt(hex.slice(6, 8), 16) / 255 : 1;
    return { r, g, b, a };
  }
  const match = RGB.exec(trimmed);
  if (!match) return null;
  const r = Number(match[1]);
  const g = Number(match[2]);
  const b = Number(match[3]);
  const a = match[4] === undefined ? 1 : Number(match[4]);
  if (r > 255 || g > 255 || b > 255 || a < 0 || a > 1) return null;
  return { r, g, b, a };
}

export function rgba(color: Rgba): string {
  const alpha = Math.round(clamp(color.a, 0, 1) * 1000) / 1000;
  return `rgba(${Math.round(color.r)}, ${Math.round(color.g)}, ${Math.round(color.b)}, ${alpha})`;
}

export function colorWithOpacity(color: string, opacity: number): string {
  const parsed = parseColor(color);
  if (!parsed) return "rgba(0, 0, 0, 0)";
  return rgba({ ...parsed, a: parsed.a * clamp(opacity, 0, 1) });
}

export function toHex(color: string): string {
  const parsed = parseColor(color);
  if (!parsed) return "#000000";
  const channel = (value: number) => Math.round(clamp(value, 0, 255)).toString(16).padStart(2, "0");
  return `#${channel(parsed.r)}${channel(parsed.g)}${channel(parsed.b)}`;
}

export function mix(base: string, target: string, amount: number): string {
  const from = parseColor(base);
  const to = parseColor(target);
  if (!from || !to) return "rgba(0, 0, 0, 0)";
  const ratio = clamp(amount, 0, 1);
  const channel = (left: number, right: number) => Math.round(left + (right - left) * ratio);
  return rgba({
    r: channel(from.r, to.r),
    g: channel(from.g, to.g),
    b: channel(from.b, to.b),
    a: from.a + (to.a - from.a) * ratio
  });
}

export function luminance(color: string): number {
  const parsed = parseColor(color);
  if (!parsed) return 1;
  const channel = (value: number) => {
    const scaled = value / 255;
    return scaled <= 0.03928 ? scaled / 12.92 : ((scaled + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(parsed.r) + 0.7152 * channel(parsed.g) + 0.0722 * channel(parsed.b);
}

export function contrastRatio(background: string, foreground: string): number {
  const lighter = Math.max(luminance(background), luminance(foreground));
  const darker = Math.min(luminance(background), luminance(foreground));
  return (lighter + 0.05) / (darker + 0.05);
}

export function readableText(background: string): string {
  const dark = "#172033";
  const light = "#f8fafc";
  return contrastRatio(background, dark) >= contrastRatio(background, light) ? dark : light;
}
