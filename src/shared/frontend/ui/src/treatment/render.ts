import { colorWithOpacity, contrastRatio, luminance, mix, parseColor, readableText } from "./color";
import { applyPatch } from "./defaults";
import type {
  ComponentKind,
  DecorationTreatment,
  GradientDefinition,
  InteractionState,
  ShadowLayer,
  SurfaceTreatment,
  TreatmentDefinition,
  TreatmentMode,
  TreatmentViewport
} from "./types";
import { COMPONENT_CAPABILITIES, TREATMENT_ID_PATTERN } from "./types";
import { validateTreatment } from "./validate";

export const TREATMENT_ENGINE_CSS = `
[data-vt]{background:var(--vt-background);border-style:var(--vt-border-style,solid);border-color:var(--vt-border-color,transparent);border-width:var(--vt-border-width,0);border-radius:var(--vt-radius,0);box-shadow:var(--vt-shadow,none);backdrop-filter:var(--vt-blur,none);-webkit-backdrop-filter:var(--vt-blur,none);color:var(--vt-text,inherit);transition:var(--vt-transition,none)}
[data-vt]:hover{background:var(--vt-hover-background,var(--vt-background));box-shadow:var(--vt-hover-shadow,var(--vt-shadow));transform:var(--vt-hover-transform,none)}
[data-vt]:focus-visible{outline:2px solid var(--color-focus,#2563eb);outline-offset:2px}
[data-vt]:active{transform:var(--vt-active-transform,var(--vt-hover-transform,none))}
[data-vt][data-selected="true"]{box-shadow:var(--vt-selected-shadow,var(--vt-shadow))}
[data-vt]:disabled,[data-vt][aria-disabled="true"]{opacity:var(--vt-disabled-opacity,.55)}
[data-vt] .vt-cell,[data-vt] .vt-head{background:color-mix(in srgb,var(--vt-text) 7%,var(--vt-fallback-background));color:var(--vt-text);border-color:color-mix(in srgb,var(--vt-text) 18%,transparent)}
[data-vt] .vt-head{background:color-mix(in srgb,var(--vt-text) 14%,var(--vt-fallback-background))}
[data-vt] tbody tr:hover .vt-cell{background:color-mix(in srgb,var(--vt-text) 16%,var(--vt-fallback-background))}
[data-vt] tr[data-selected="true"] .vt-cell{background:color-mix(in srgb,var(--color-primary,#2563eb) 24%,var(--vt-fallback-background))}
[data-vt] .vt-search{color:var(--vt-text);background:color-mix(in srgb,var(--vt-text) 7%,var(--vt-fallback-background));border:1px solid color-mix(in srgb,var(--vt-text) 22%,transparent);border-radius:6px;padding:6px 8px}
[data-vt] .vt-pager,[data-vt] .vt-pager button{color:var(--vt-text)}
@media (prefers-reduced-motion: reduce){[data-vt]{transition:none !important;transform:none !important}}
@supports not ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))){[data-vt]{background:var(--vt-fallback-background,var(--vt-background));backdrop-filter:none;-webkit-backdrop-filter:none}}
`.trim();

const NOISE_LAYER = "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='80' height='80'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='.85' numOctaves='2'/></filter><rect width='100%25' height='100%25' filter='url(%23n)' opacity='.5'/></svg>\")";

const ELEVATION = [
  { y: 0, blur: 0, opacity: 0 },
  { y: 1, blur: 2, opacity: 0.06 },
  { y: 4, blur: 12, opacity: 0.08 },
  { y: 10, blur: 24, opacity: 0.12 },
  { y: 16, blur: 40, opacity: 0.16 },
  { y: 24, blur: 48, opacity: 0.2 }
] as const;

export interface RenderedTreatment {
  readonly scope: string;
  readonly variables: Readonly<Record<string, string>>;
  readonly warnings: readonly string[];
  readonly errors: readonly string[];
}

export function renderTreatment(input: {
  definition: TreatmentDefinition;
  component: ComponentKind;
  mode: TreatmentMode;
  viewport: TreatmentViewport;
  pageColor?: string;
}): RenderedTreatment {
  const validated = validateTreatment(input.definition);
  if (!validated.ok) {
    return { scope: "invalid", variables: {}, warnings: [], errors: validated.issues.map((issue) => issue.message) };
  }
  const modePatch = input.mode === "dark" ? validated.value.dark : validated.value.light;
  const viewportPatch = input.viewport === "compact"
    ? validated.value.responsive.compact
    : input.viewport === "wide"
      ? validated.value.responsive.wide
      : null;
  const resolved = applyPatch(applyPatch(validated.value, modePatch), viewportPatch);
  const adapted = applyCapabilities(resolved, input.component);
  const page = input.pageColor && parseColor(input.pageColor)
    ? input.pageColor
    : input.mode === "dark" ? "#0f1724" : "#f5f7fb";
  const painted = paint(adapted.definition, page);
  const contrast = contrastRatio(painted.sample, painted.text);
  const warnings = [...adapted.warnings];
  if (contrast < 4.5) warnings.push("Text contrast is below 4.5:1 for this surface. Choose a stronger surface color.");
  return { scope: scopeId(validated.value.id), variables: painted.variables, warnings, errors: [] };
}

export function gradientCss(gradient: GradientDefinition): string {
  if (gradient.type === "linear") return `linear-gradient(${gradient.angle}deg, ${stopList(gradient.stops)})`;
  if (gradient.type === "radial") return `radial-gradient(circle at ${gradient.positionX}% ${gradient.positionY}%, ${stopList(gradient.stops)})`;
  if (gradient.type === "conic") return `conic-gradient(from ${gradient.angle}deg at ${gradient.positionX}% ${gradient.positionY}%, ${stopList(gradient.stops)})`;
  return gradient.layers.map((layer) => gradientCss(layer)).join(", ");
}

export function scopeId(id: string): string {
  const cleaned = id.toLowerCase().replace(/[^a-z0-9-]/g, "-").replace(/-+/g, "-").replace(/^-|-$/g, "");
  const scoped = cleaned.length > 0 ? cleaned.slice(0, 64) : "treatment";
  return TREATMENT_ID_PATTERN.test(scoped) ? scoped : "treatment";
}

function paint(definition: TreatmentDefinition, page: string): { variables: Record<string, string>; sample: string; text: string } {
  const surface = definition.surface;
  const sample = sampleColor(surface, page);
  const text = readableText(sample);
  const blur = surface.backdropBlurPx > 0 ? `blur(${surface.backdropBlurPx}px)` : "none";
  const radius = definition.border.radius;
  const borderWidth = definition.border.sides
    ? `${definition.border.sides.top}px ${definition.border.sides.right}px ${definition.border.sides.bottom}px ${definition.border.sides.left}px`
    : `${definition.border.widthPx}px`;
  const gradientBorder = definition.border.style === "gradient" || definition.border.style === "directional";
  const background = backgroundLayers(definition, gradientBorder, page);
  const fallback = surface.kind === "transparent"
    ? "transparent"
    : colorWithOpacity(surface.backgroundColor, Math.max(surface.backgroundOpacity, 0.92));
  const shadow = shadowValue(definition, surface.backgroundColor);
  const hover = definition.interaction.hover;
  const hoverBackground = hoverBackgroundValue(definition, background);
  const hoverShadow = hoverShadowValue(definition, shadow);
  const duration = definition.interaction.durationMs;
  const easing = definition.interaction.easing;
  return {
    sample,
    text,
    variables: {
      "--vt-background": background,
      "--vt-fallback-background": fallback,
      "--vt-border-style": gradientBorder ? "solid" : definition.border.style === "transparent" ? "solid" : definition.border.style,
      "--vt-border-color": gradientBorder || definition.border.style === "transparent" ? "transparent" : colorWithOpacity(definition.border.color, 1),
      "--vt-border-width": borderWidth,
      "--vt-radius": `${radius.topLeft}px ${radius.topRight}px ${radius.bottomRight}px ${radius.bottomLeft}px`,
      "--vt-shadow": shadow,
      "--vt-blur": blur,
      "--vt-text": text,
      "--vt-transition": `background-color ${duration}ms ${easing}, box-shadow ${duration}ms ${easing}, transform ${duration}ms ${easing}, border-color ${duration}ms ${easing}`,
      "--vt-hover-background": hoverBackground,
      "--vt-hover-shadow": hoverShadow,
      "--vt-hover-transform": transformValue(hover),
      "--vt-active-transform": transformValue(definition.interaction.active ?? hover),
      "--vt-selected-shadow": definition.interaction.selected?.glowIntensity && definition.shadow.glow
        ? [shadow, glowShadow({ ...definition.shadow.glow, intensity: definition.interaction.selected.glowIntensity })].filter(Boolean).join(", ")
        : shadow,
      "--vt-disabled-opacity": String(definition.interaction.disabledOpacity)
    }
  };
}

function backgroundLayers(definition: TreatmentDefinition, gradientBorder: boolean, page: string): string {
  const surface = definition.surface;
  const decoration = definition.decoration;
  const layers: string[] = [];
  const protectText = luminance(surface.backgroundColor) < 0.42 && luminance(page) > 0.45;
  if (decoration.opacity > 0) {
    const alpha = protectText ? Math.min(decoration.opacity, 0.5) : decoration.opacity;
    if (decoration.shape === "orb") {
      const tint = protectText ? definition.border.color : "#ffffff";
      const orbAlpha = protectText ? 0.42 * alpha : 0.38 * alpha;
      layers.push(`radial-gradient(circle at 100% 0%, ${colorWithOpacity(tint, orbAlpha)}, transparent ${protectText ? "32%" : "46%"})`);
    }
    if (decoration.shape === "band") layers.push(`linear-gradient(100deg, transparent, ${colorWithOpacity("#ffffff", (protectText ? 0.12 : 0.28) * alpha)}, transparent)`);
    if (decoration.shape === "corner") layers.push(`radial-gradient(circle at 100% 100%, ${colorWithOpacity(surface.backgroundColor, 0.45 * alpha)}, transparent 48%)`);
    if (decoration.innerHighlight || surface.highlight) {
      layers.push(`linear-gradient(180deg, ${colorWithOpacity("#ffffff", (protectText ? 0.16 : 0.42) * alpha)}, transparent ${protectText ? "20%" : "42%"})`);
    }
    if (decoration.gradientOverlay) layers.push(gradientCss(decoration.gradientOverlay));
    if (decoration.noise && decoration.noiseOpacity > 0) layers.push(NOISE_LAYER);
  } else if (surface.highlight) {
    layers.push("linear-gradient(180deg, rgba(255, 255, 255, 0.42), transparent 42%)");
  }
  const fill = surfaceFill(surface);
  if (gradientBorder && definition.border.gradient) {
    const clipped = [
      ...layers.flatMap((layer) => splitTopLevel(layer).map((part) => `${asBackgroundImage(part)} padding-box`)),
      ...splitTopLevel(fill).map((part) => `${asBackgroundImage(part)} padding-box`),
      `${gradientCss(definition.border.gradient)} border-box`
    ];
    return clipped.join(", ");
  }
  return [...layers, fill].join(", ");
}

function splitTopLevel(value: string): string[] {
  const parts: string[] = [];
  let current = "";
  let depth = 0;
  for (const char of value) {
    if (char === "(") depth += 1;
    else if (char === ")") depth = Math.max(0, depth - 1);
    else if (char === "," && depth === 0) {
      parts.push(current.trim());
      current = "";
      continue;
    }
    current += char;
  }
  if (current.trim()) parts.push(current.trim());
  return parts;
}

function asBackgroundImage(value: string): string {
  if (value.includes("gradient(") || value.includes("url(")) return value;
  return `linear-gradient(${value}, ${value})`;
}

function surfaceFill(surface: SurfaceTreatment): string {
  if (surface.kind === "transparent") return "transparent";
  const flat = colorWithOpacity(surface.backgroundColor, surface.backgroundOpacity);
  if ((surface.kind === "gradient" || surface.kind === "layered" || surface.kind === "glass" || surface.kind === "frosted") && surface.gradient) {
    const gradient = gradientCss(surface.gradient);
    if (surface.kind === "layered" && surface.overlay) return `${gradientCss(surface.overlay)}, ${gradient}, ${flat}`;
    if (surface.overlay) return `${gradientCss(surface.overlay)}, ${gradient}`;
    return gradient;
  }
  if (surface.overlay) return `${gradientCss(surface.overlay)}, ${flat}`;
  return flat;
}

function sampleColor(surface: SurfaceTreatment, page: string): string {
  const source = surface.gradient?.type === "mesh"
    ? surface.gradient.layers[0]?.stops[0]?.color
    : surface.gradient && "stops" in surface.gradient
      ? surface.gradient.stops[0]?.color
      : surface.backgroundColor;
  const color = source ?? surface.backgroundColor;
  if (surface.kind === "transparent") return page;
  if (surface.backgroundOpacity < 0.98 || surface.kind === "glass" || surface.kind === "frosted" || surface.kind === "translucent") {
    return mix(page, color, surface.backgroundOpacity);
  }
  return color;
}

function shadowValue(definition: TreatmentDefinition, background: string): string {
  const parts: string[] = [];
  if (definition.shadow.neumorphic) {
    parts.push(neumorphicShadow(definition.shadow.neumorphic, background));
  } else if (definition.shadow.layers.length > 0) {
    parts.push(...definition.shadow.layers.map(layerCss));
  } else if (definition.surface.elevation > 0) {
    const step = ELEVATION[definition.surface.elevation] ?? ELEVATION[1];
    const dark = luminance(background) < 0.4;
    parts.push(`0 ${step.y}px ${step.blur}px ${colorWithOpacity(dark ? "#000000" : "#0f1724", dark ? Math.min(step.opacity * 1.8, 0.45) : step.opacity)}`);
  }
  if (definition.shadow.glow) parts.push(glowShadow(definition.shadow.glow));
  const painted = parts.filter((part) => part.length > 0);
  return painted.length > 0 ? painted.join(", ") : "none";
}

function glowShadow(glow: { color: string; intensity: number; inner: boolean; outer: boolean }): string {
  const blur = Math.round(8 + glow.intensity * 28);
  const color = colorWithOpacity(glow.color, glow.intensity);
  const parts: string[] = [];
  if (glow.outer) parts.push(`0 0 ${blur}px ${color}`);
  if (glow.inner) parts.push(`inset 0 0 ${Math.round(blur / 2)}px ${color}`);
  return parts.join(", ");
}

function neumorphicShadow(
  neumorphic: NonNullable<TreatmentDefinition["shadow"]["neumorphic"]>,
  background: string
): string {
  const darkSurface = neumorphic.scheme === "auto" ? luminance(background) < 0.45 : neumorphic.scheme === "dark";
  const radians = (neumorphic.angle * Math.PI) / 180;
  const x = Math.round(Math.cos(radians) * neumorphic.distance);
  const y = Math.round(Math.sin(radians) * neumorphic.distance);
  const light = mix(background, "#ffffff", darkSurface ? 0.08 + neumorphic.intensity * 0.12 : 0.45 + neumorphic.intensity * 0.35);
  const dark = mix(background, "#000000", darkSurface ? 0.35 + neumorphic.intensity * 0.4 : 0.12 + neumorphic.intensity * 0.2);
  const inset = neumorphic.mode === "inset" ? "inset " : "";
  return `${inset}${-x}px ${-y}px ${neumorphic.blur}px ${light}, ${inset}${x}px ${y}px ${neumorphic.blur}px ${dark}`;
}

function layerCss(layer: ShadowLayer): string {
  return `${layer.inset ? "inset " : ""}${layer.offsetX}px ${layer.offsetY}px ${layer.blur}px ${layer.spread}px ${colorWithOpacity(layer.color, layer.opacity)}`;
}

function hoverBackgroundValue(definition: TreatmentDefinition, background: string): string {
  const hover = definition.interaction.hover;
  if (!hover?.backgroundColor && hover?.backgroundOpacity === undefined) return background;
  if (definition.border.style === "gradient" || definition.border.style === "directional") return background;
  const color = hover.backgroundColor ?? definition.surface.backgroundColor;
  const opacity = hover.backgroundOpacity ?? definition.surface.backgroundOpacity;
  return colorWithOpacity(color, opacity);
}

function hoverShadowValue(definition: TreatmentDefinition, shadow: string): string {
  const hover = definition.interaction.hover;
  if (!hover?.glowIntensity || !definition.shadow.glow) return shadow;
  const extra = glowShadow({ ...definition.shadow.glow, intensity: hover.glowIntensity });
  return shadow === "none" ? extra : `${shadow}, ${extra}`;
}

function transformValue(state: InteractionState | null): string {
  if (!state) return "none";
  const parts: string[] = [];
  if (state.translateY) parts.push(`translateY(${state.translateY}px)`);
  if (state.scale) parts.push(`scale(${state.scale})`);
  return parts.length > 0 ? parts.join(" ") : "none";
}

function stopList(stops: readonly { color: string; position: number }[]): string {
  return stops.map((stop) => `${colorWithOpacity(stop.color, 1)} ${stop.position}%`).join(", ");
}

function applyCapabilities(definition: TreatmentDefinition, component: ComponentKind): { definition: TreatmentDefinition; warnings: string[] } {
  const capability = COMPONENT_CAPABILITIES[component];
  let surface = definition.surface;
  let shadow = definition.shadow;
  let border = definition.border;
  let decoration = definition.decoration;
  let interaction = definition.interaction;
  const warnings: string[] = [];
  if (surface.backdropBlurPx > capability.maxBlur) {
    warnings.push(`${label(component)} limits backdrop blur to ${capability.maxBlur}px so text stays readable.`);
    surface = { ...surface, backdropBlurPx: capability.maxBlur };
  }
  if (surface.elevation > capability.maxElevation) {
    warnings.push(`${label(component)} limits elevation to ${capability.maxElevation}.`);
    surface = { ...surface, elevation: capability.maxElevation };
  }
  if (!capability.neumorphic && shadow.neumorphic) {
    warnings.push(`${label(component)} does not use neumorphic shadows, so the focus outline stays visible.`);
    shadow = { ...shadow, neumorphic: null };
  }
  if (!capability.glow && shadow.glow) {
    warnings.push(`${label(component)} does not use glow.`);
    shadow = { ...shadow, glow: null };
  }
  if (!capability.mesh && surface.gradient?.type === "mesh") {
    warnings.push(`${label(component)} does not use mesh gradients. The first mesh layer is kept.`);
    surface = { ...surface, gradient: surface.gradient.layers[0] ?? null };
  }
  if (!capability.gradientBorder && (border.style === "gradient" || border.style === "directional")) {
    warnings.push(`${label(component)} does not use gradient borders.`);
    border = { ...border, style: "solid" };
  }
  if (!capability.decoration && hasDecoration(decoration)) {
    warnings.push(`${label(component)} does not render decorative overlays.`);
    decoration = { ...decoration, gradientOverlay: null, noise: false, innerHighlight: false, shape: "none" };
  }
  if (!capability.transform) {
    const hover = stripTransform(interaction.hover);
    const active = stripTransform(interaction.active);
    if (hover !== interaction.hover || active !== interaction.active) {
      warnings.push(`${label(component)} does not use transform effects.`);
      interaction = { ...interaction, hover, active };
    }
  }
  return { definition: { ...definition, surface, shadow, border, decoration, interaction }, warnings };
}

function hasDecoration(decoration: DecorationTreatment): boolean {
  return decoration.noise || decoration.innerHighlight || decoration.shape !== "none" || decoration.gradientOverlay !== null;
}

function stripTransform(state: InteractionState | null): InteractionState | null {
  if (!state?.translateY && !state?.scale) return state;
  const next: InteractionState = {};
  if (state.backgroundColor) next.backgroundColor = state.backgroundColor;
  if (state.backgroundOpacity !== undefined) next.backgroundOpacity = state.backgroundOpacity;
  if (state.glowIntensity !== undefined) next.glowIntensity = state.glowIntensity;
  return next.backgroundColor || next.backgroundOpacity !== undefined || next.glowIntensity !== undefined ? next : null;
}

function label(component: ComponentKind): string {
  return component.charAt(0).toUpperCase() + component.slice(1);
}
