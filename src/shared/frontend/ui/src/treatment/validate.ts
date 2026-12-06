import { isUnsafe, parseColor } from "./color";
import type {
  BorderRadius,
  BorderSides,
  BorderStyle,
  BorderTreatment,
  DecorationShape,
  DecorationTreatment,
  GradientDefinition,
  GradientStop,
  InteractionState,
  InteractionTreatment,
  ShadowLayer,
  ShadowTreatment,
  SurfaceKind,
  SurfaceTreatment,
  TreatmentDefinition,
  TreatmentIssue,
  TreatmentPatch
} from "./types";
import {
  BORDER_STYLES,
  DECORATION_SHAPES,
  EASINGS,
  HOVER_PRESETS,
  SURFACE_KINDS,
  TREATMENT_ID_PATTERN,
  TREATMENT_SCHEMA_VERSION
} from "./types";

export interface ValidTreatment {
  readonly ok: true;
  readonly value: TreatmentDefinition;
  readonly issues: readonly TreatmentIssue[];
}

export interface InvalidTreatment {
  readonly ok: false;
  readonly issues: readonly TreatmentIssue[];
}

export type TreatmentValidation = ValidTreatment | InvalidTreatment;

export function validateTreatment(value: unknown): TreatmentValidation {
  const issues: TreatmentIssue[] = [];
  if (!isRecord(value)) return invalid([{ path: "treatment", code: "invalid-type", message: "A treatment must be an object." }]);
  collectUnsafe(value, "treatment", issues);
  if (value.schemaVersion !== TREATMENT_SCHEMA_VERSION) {
    issues.push({ path: "schemaVersion", code: "unsupported-version", message: "Treatment schema version is not supported." });
  }
  const id = readId(value.id, "id", issues);
  const presetId = value.presetId === null ? null : readId(value.presetId, "presetId", issues);
  const surface = readSurface(value.surface, "surface", issues);
  const border = readBorder(value.border, "border", issues);
  const shadow = readShadow(value.shadow, "shadow", issues);
  const decoration = readDecoration(value.decoration, "decoration", issues);
  const interaction = readInteraction(value.interaction, "interaction", issues);
  const light = readPatch(value.light, "light", issues);
  const dark = readPatch(value.dark, "dark", issues);
  const responsive = isRecord(value.responsive) ? value.responsive : null;
  if (!responsive) issues.push({ path: "responsive", code: "invalid-type", message: "Responsive overrides must be an object." });
  const compact = readPatch(responsive?.compact ?? null, "responsive.compact", issues);
  const wide = readPatch(responsive?.wide ?? null, "responsive.wide", issues);
  if (issues.length > 0 || !surface || !border || !shadow || !decoration || !interaction || id === null) {
    return invalid(issues);
  }
  return {
    ok: true,
    issues: [],
    value: {
      schemaVersion: TREATMENT_SCHEMA_VERSION,
      id,
      presetId,
      surface,
      border,
      shadow,
      decoration,
      interaction,
      light,
      dark,
      responsive: { compact, wide }
    }
  };
}

export function validatePatchValue(value: unknown, path: string): { patch: TreatmentPatch | null; issues: readonly TreatmentIssue[] } {
  const issues: TreatmentIssue[] = [];
  const patch = readPatch(value, path, issues);
  return { patch, issues };
}

function readSurface(value: unknown, path: string, issues: TreatmentIssue[]): SurfaceTreatment | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Surface treatment must be an object." });
    return null;
  }
  const kind = readEnum(value.kind, SURFACE_KINDS, `${path}.kind`, "Surface kind is not supported.", issues);
  const backgroundColor = readColor(value.backgroundColor, `${path}.backgroundColor`, issues);
  const backgroundOpacity = readNumber(value.backgroundOpacity, 0, 1, `${path}.backgroundOpacity`, issues);
  const gradient = readGradient(value.gradient, `${path}.gradient`, issues);
  const overlay = readGradient(value.overlay, `${path}.overlay`, issues);
  const backdropBlurPx = readNumber(value.backdropBlurPx, 0, 32, `${path}.backdropBlurPx`, issues);
  const radiusPx = readNumber(value.radiusPx, 0, 64, `${path}.radiusPx`, issues);
  const elevation = readNumber(value.elevation, 0, 5, `${path}.elevation`, issues);
  if (typeof value.highlight !== "boolean") {
    issues.push({ path: `${path}.highlight`, code: "invalid-type", message: "Surface highlight must be true or false." });
  }
  if (!kind || backgroundColor === null || backgroundOpacity === null || backdropBlurPx === null || radiusPx === null || elevation === null || typeof value.highlight !== "boolean") {
    return null;
  }
  if ((kind === "gradient" || kind === "layered") && gradient === null) {
    issues.push({ path: `${path}.gradient`, code: "missing-gradient", message: "Gradient and layered surfaces require a gradient." });
    return null;
  }
  return { kind: kind as SurfaceKind, backgroundColor, backgroundOpacity, gradient, overlay, backdropBlurPx, highlight: value.highlight, radiusPx, elevation };
}

function readBorder(value: unknown, path: string, issues: TreatmentIssue[]): BorderTreatment | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Border treatment must be an object." });
    return null;
  }
  const style = readEnum(value.style, BORDER_STYLES, `${path}.style`, "Border style is not supported.", issues);
  const widthPx = readNumber(value.widthPx, 0, 16, `${path}.widthPx`, issues);
  const sides = readSides(value.sides, `${path}.sides`, issues);
  const color = readColor(value.color, `${path}.color`, issues);
  const gradient = readGradient(value.gradient, `${path}.gradient`, issues);
  const radius = readRadius(value.radius, `${path}.radius`, issues);
  if (!style || widthPx === null || color === null || !radius) return null;
  if ((style === "gradient" || style === "directional") && gradient === null) {
    issues.push({ path: `${path}.gradient`, code: "missing-gradient", message: "Gradient borders require a gradient." });
    return null;
  }
  return { style: style as BorderStyle, widthPx, sides, color, gradient, radius };
}

function readShadow(value: unknown, path: string, issues: TreatmentIssue[]): ShadowTreatment | null {
  if (!isRecord(value) || !Array.isArray(value.layers)) {
    issues.push({ path, code: "invalid-type", message: "Shadow treatment must include a layer list." });
    return null;
  }
  if (value.layers.length > 6) {
    issues.push({ path: `${path}.layers`, code: "too-many-layers", message: "A treatment can use at most six shadow layers." });
    return null;
  }
  const layers: ShadowLayer[] = [];
  for (let index = 0; index < value.layers.length; index += 1) {
    const layer = readShadowLayer(value.layers[index], `${path}.layers.${index}`, issues);
    if (!layer) return null;
    layers.push(layer);
  }
  const glow = readGlow(value.glow, `${path}.glow`, issues);
  const neumorphic = readNeumorphic(value.neumorphic, `${path}.neumorphic`, issues);
  if (value.glow !== null && !glow) return null;
  if (value.neumorphic !== null && !neumorphic) return null;
  return { layers, glow, neumorphic };
}

function readShadowLayer(value: unknown, path: string, issues: TreatmentIssue[]): ShadowLayer | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "A shadow layer must be an object." });
    return null;
  }
  const id = readId(value.id, `${path}.id`, issues);
  const offsetX = readNumber(value.offsetX, -40, 40, `${path}.offsetX`, issues);
  const offsetY = readNumber(value.offsetY, -40, 40, `${path}.offsetY`, issues);
  const blur = readNumber(value.blur, 0, 80, `${path}.blur`, issues);
  const spread = readNumber(value.spread, -20, 40, `${path}.spread`, issues);
  const color = readColor(value.color, `${path}.color`, issues);
  const opacity = readNumber(value.opacity, 0, 1, `${path}.opacity`, issues);
  if (typeof value.inset !== "boolean" || id === null || offsetX === null || offsetY === null || blur === null || spread === null || color === null || opacity === null) {
    if (typeof value.inset !== "boolean") issues.push({ path: `${path}.inset`, code: "invalid-type", message: "Shadow inset must be true or false." });
    return null;
  }
  return { id, inset: value.inset, offsetX, offsetY, blur, spread, color, opacity };
}

function readGlow(value: unknown, path: string, issues: TreatmentIssue[]) {
  if (value === null) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Glow must be an object or null." });
    return null;
  }
  const color = readColor(value.color, `${path}.color`, issues);
  const intensity = readNumber(value.intensity, 0, 1, `${path}.intensity`, issues);
  if (typeof value.inner !== "boolean" || typeof value.outer !== "boolean" || color === null || intensity === null) {
    issues.push({ path, code: "invalid-glow", message: "Glow needs a color, intensity, and inner and outer flags." });
    return null;
  }
  if (!value.inner && !value.outer) {
    issues.push({ path, code: "empty-glow", message: "Glow must enable an inner or outer glow." });
    return null;
  }
  return { color, intensity, inner: value.inner, outer: value.outer };
}

function readNeumorphic(value: unknown, path: string, issues: TreatmentIssue[]): import("./types").NeumorphicTreatment | null {
  if (value === null) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Neumorphism must be an object or null." });
    return null;
  }
  const mode = value.mode === "raised" || value.mode === "inset" ? value.mode : null;
  const scheme = value.scheme === "light" || value.scheme === "dark" || value.scheme === "auto" ? value.scheme : null;
  const distance = readNumber(value.distance, 1, 24, `${path}.distance`, issues);
  const blur = readNumber(value.blur, 2, 48, `${path}.blur`, issues);
  const intensity = readNumber(value.intensity, 0, 1, `${path}.intensity`, issues);
  const angle = readNumber(value.angle, 0, 360, `${path}.angle`, issues);
  if (!mode || !scheme || distance === null || blur === null || intensity === null || angle === null) {
    issues.push({ path, code: "invalid-neumorphic", message: "Neumorphism settings are incomplete or out of range." });
    return null;
  }
  return { mode, distance, blur, intensity, angle, scheme };
}

function readDecoration(value: unknown, path: string, issues: TreatmentIssue[]): DecorationTreatment | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Decoration treatment must be an object." });
    return null;
  }
  const gradientOverlay = readGradient(value.gradientOverlay, `${path}.gradientOverlay`, issues);
  const noiseOpacity = readNumber(value.noiseOpacity, 0, 0.35, `${path}.noiseOpacity`, issues);
  const opacity = readNumber(value.opacity, 0, 1, `${path}.opacity`, issues);
  const shape = readEnum(value.shape, DECORATION_SHAPES, `${path}.shape`, "Decoration shape is not supported.", issues);
  if (typeof value.noise !== "boolean" || typeof value.innerHighlight !== "boolean" || noiseOpacity === null || opacity === null || !shape) {
    return null;
  }
  return {
    gradientOverlay,
    noise: value.noise,
    noiseOpacity,
    innerHighlight: value.innerHighlight,
    shape: shape as DecorationShape,
    opacity
  };
}

function readInteraction(value: unknown, path: string, issues: TreatmentIssue[]): InteractionTreatment | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "Interaction treatment must be an object." });
    return null;
  }
  const hoverPreset = readEnum(value.hoverPreset, HOVER_PRESETS, `${path}.hoverPreset`, "Hover preset is not supported.", issues);
  const easing = readEnum(value.easing, EASINGS, `${path}.easing`, "Easing is not supported.", issues);
  const hover = readState(value.hover, `${path}.hover`, issues);
  const focus = readState(value.focus, `${path}.focus`, issues);
  const active = readState(value.active, `${path}.active`, issues);
  const selected = readState(value.selected, `${path}.selected`, issues);
  const disabledOpacity = readNumber(value.disabledOpacity, 0.3, 1, `${path}.disabledOpacity`, issues);
  const durationMs = readNumber(value.durationMs, 0, 600, `${path}.durationMs`, issues);
  if (value.reducedMotion !== "respect") {
    issues.push({ path: `${path}.reducedMotion`, code: "invalid-motion", message: "Reduced motion must be respected." });
  }
  if (!hoverPreset || !easing || disabledOpacity === null || durationMs === null || value.reducedMotion !== "respect") return null;
  if (value.hover !== null && !hover) return null;
  if (value.focus !== null && !focus) return null;
  if (value.active !== null && !active) return null;
  if (value.selected !== null && !selected) return null;
  return {
    hoverPreset: hoverPreset as InteractionTreatment["hoverPreset"],
    hover,
    focus,
    active,
    selected,
    disabledOpacity,
    durationMs,
    easing: easing as InteractionTreatment["easing"],
    reducedMotion: "respect"
  };
}

function readState(value: unknown, path: string, issues: TreatmentIssue[]): InteractionState | null {
  if (value === null) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "An interaction state must be an object or null." });
    return null;
  }
  const state: InteractionState = {};
  if ("backgroundColor" in value) {
    const color = readColor(value.backgroundColor, `${path}.backgroundColor`, issues);
    if (color === null) return null;
    state.backgroundColor = color;
  }
  if ("backgroundOpacity" in value) {
    const opacity = readNumber(value.backgroundOpacity, 0, 1, `${path}.backgroundOpacity`, issues);
    if (opacity === null) return null;
    state.backgroundOpacity = opacity;
  }
  if ("glowIntensity" in value) {
    const intensity = readNumber(value.glowIntensity, 0, 1, `${path}.glowIntensity`, issues);
    if (intensity === null) return null;
    state.glowIntensity = intensity;
  }
  if ("translateY" in value) {
    const translateY = readNumber(value.translateY, -4, 4, `${path}.translateY`, issues);
    if (translateY === null) return null;
    state.translateY = translateY;
  }
  if ("scale" in value) {
    const scale = readNumber(value.scale, 0.98, 1.03, `${path}.scale`, issues);
    if (scale === null) return null;
    state.scale = scale;
  }
  return state;
}

function readPatch(value: unknown, path: string, issues: TreatmentIssue[]): TreatmentPatch | null {
  if (value === null) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-type", message: "A treatment override must be an object or null." });
    return null;
  }
  collectUnsafe(value, path, issues);
  const patch: TreatmentPatch = {};
  if ("surface" in value && value.surface !== undefined) {
    if (!isRecord(value.surface)) {
      issues.push({ path: `${path}.surface`, code: "invalid-type", message: "Surface override must be an object." });
      return null;
    }
    const surface: Partial<SurfaceTreatment> = {};
    if ("kind" in value.surface) {
      const kind = readEnum(value.surface.kind, SURFACE_KINDS, `${path}.surface.kind`, "Surface kind is not supported.", issues);
      if (!kind) return null;
      surface.kind = kind as SurfaceKind;
    }
    if ("backgroundColor" in value.surface) {
      const color = readColor(value.surface.backgroundColor, `${path}.surface.backgroundColor`, issues);
      if (color === null) return null;
      surface.backgroundColor = color;
    }
    if ("backgroundOpacity" in value.surface) {
      const opacity = readNumber(value.surface.backgroundOpacity, 0, 1, `${path}.surface.backgroundOpacity`, issues);
      if (opacity === null) return null;
      surface.backgroundOpacity = opacity;
    }
    if ("gradient" in value.surface) {
      const gradient = readGradient(value.surface.gradient, `${path}.surface.gradient`, issues);
      if (value.surface.gradient !== null && gradient === null) return null;
      surface.gradient = gradient;
    }
    if ("overlay" in value.surface) {
      const overlay = readGradient(value.surface.overlay, `${path}.surface.overlay`, issues);
      if (value.surface.overlay !== null && overlay === null) return null;
      surface.overlay = overlay;
    }
    if ("backdropBlurPx" in value.surface) {
      const blur = readNumber(value.surface.backdropBlurPx, 0, 32, `${path}.surface.backdropBlurPx`, issues);
      if (blur === null) return null;
      surface.backdropBlurPx = blur;
    }
    if ("highlight" in value.surface) {
      if (typeof value.surface.highlight !== "boolean") return null;
      surface.highlight = value.surface.highlight;
    }
    if ("radiusPx" in value.surface) {
      const radius = readNumber(value.surface.radiusPx, 0, 64, `${path}.surface.radiusPx`, issues);
      if (radius === null) return null;
      surface.radiusPx = radius;
    }
    if ("elevation" in value.surface) {
      const elevation = readNumber(value.surface.elevation, 0, 5, `${path}.surface.elevation`, issues);
      if (elevation === null) return null;
      surface.elevation = elevation;
    }
    patch.surface = surface;
  }
  if ("border" in value && value.border !== undefined) {
    if (!isRecord(value.border)) return null;
    const border: Partial<BorderTreatment> = {};
    if ("style" in value.border) {
      const style = readEnum(value.border.style, BORDER_STYLES, `${path}.border.style`, "Border style is not supported.", issues);
      if (!style) return null;
      border.style = style as BorderStyle;
    }
    if ("widthPx" in value.border) {
      const width = readNumber(value.border.widthPx, 0, 16, `${path}.border.widthPx`, issues);
      if (width === null) return null;
      border.widthPx = width;
    }
    if ("color" in value.border) {
      const color = readColor(value.border.color, `${path}.border.color`, issues);
      if (color === null) return null;
      border.color = color;
    }
    if ("gradient" in value.border) {
      const gradient = readGradient(value.border.gradient, `${path}.border.gradient`, issues);
      if (value.border.gradient !== null && gradient === null) return null;
      border.gradient = gradient;
    }
    if ("sides" in value.border) {
      border.sides = readSides(value.border.sides, `${path}.border.sides`, issues);
    }
    if ("radius" in value.border && value.border.radius !== undefined) {
      const radius = readRadius(value.border.radius, `${path}.border.radius`, issues);
      if (!radius) return null;
      border.radius = radius;
    }
    patch.border = border;
  }
  if ("shadow" in value && value.shadow !== undefined) {
    if (!isRecord(value.shadow)) return null;
    const shadow: Partial<ShadowTreatment> = {};
    if ("layers" in value.shadow) {
      const parsed = readShadow({ layers: value.shadow.layers, glow: null, neumorphic: null }, `${path}.shadow`, issues);
      if (!parsed) return null;
      shadow.layers = parsed.layers;
    }
    if ("glow" in value.shadow) {
      const glow = readGlow(value.shadow.glow, `${path}.shadow.glow`, issues);
      if (value.shadow.glow !== null && !glow) return null;
      shadow.glow = glow;
    }
    if ("neumorphic" in value.shadow) {
      const neumorphic = readNeumorphic(value.shadow.neumorphic, `${path}.shadow.neumorphic`, issues);
      if (value.shadow.neumorphic !== null && !neumorphic) return null;
      shadow.neumorphic = neumorphic;
    }
    patch.shadow = shadow;
  }
  if ("decoration" in value && value.decoration !== undefined) {
    if (!isRecord(value.decoration)) return null;
    const decoration: Partial<DecorationTreatment> = {};
    if ("gradientOverlay" in value.decoration) {
      const overlay = readGradient(value.decoration.gradientOverlay, `${path}.decoration.gradientOverlay`, issues);
      if (value.decoration.gradientOverlay !== null && overlay === null) return null;
      decoration.gradientOverlay = overlay;
    }
    if ("noise" in value.decoration) {
      if (typeof value.decoration.noise !== "boolean") return null;
      decoration.noise = value.decoration.noise;
    }
    if ("noiseOpacity" in value.decoration) {
      const noiseOpacity = readNumber(value.decoration.noiseOpacity, 0, 0.35, `${path}.decoration.noiseOpacity`, issues);
      if (noiseOpacity === null) return null;
      decoration.noiseOpacity = noiseOpacity;
    }
    if ("innerHighlight" in value.decoration) {
      if (typeof value.decoration.innerHighlight !== "boolean") return null;
      decoration.innerHighlight = value.decoration.innerHighlight;
    }
    if ("shape" in value.decoration) {
      const shape = readEnum(value.decoration.shape, DECORATION_SHAPES, `${path}.decoration.shape`, "Decoration shape is not supported.", issues);
      if (!shape) return null;
      decoration.shape = shape as DecorationShape;
    }
    if ("opacity" in value.decoration) {
      const opacity = readNumber(value.decoration.opacity, 0, 1, `${path}.decoration.opacity`, issues);
      if (opacity === null) return null;
      decoration.opacity = opacity;
    }
    patch.decoration = decoration;
  }
  if ("interaction" in value && value.interaction !== undefined) {
    if (!isRecord(value.interaction)) return null;
    const interaction: Partial<InteractionTreatment> = {};
    if ("hoverPreset" in value.interaction) {
      const hoverPreset = readEnum(value.interaction.hoverPreset, HOVER_PRESETS, `${path}.interaction.hoverPreset`, "Hover preset is not supported.", issues);
      if (!hoverPreset) return null;
      interaction.hoverPreset = hoverPreset as InteractionTreatment["hoverPreset"];
    }
    if ("hover" in value.interaction) {
      const hover = readState(value.interaction.hover, `${path}.interaction.hover`, issues);
      if (value.interaction.hover !== null && !hover) return null;
      interaction.hover = hover;
    }
    if ("focus" in value.interaction) {
      const focus = readState(value.interaction.focus, `${path}.interaction.focus`, issues);
      if (value.interaction.focus !== null && !focus) return null;
      interaction.focus = focus;
    }
    if ("active" in value.interaction) {
      const active = readState(value.interaction.active, `${path}.interaction.active`, issues);
      if (value.interaction.active !== null && !active) return null;
      interaction.active = active;
    }
    if ("selected" in value.interaction) {
      const selected = readState(value.interaction.selected, `${path}.interaction.selected`, issues);
      if (value.interaction.selected !== null && !selected) return null;
      interaction.selected = selected;
    }
    if ("disabledOpacity" in value.interaction) {
      const disabledOpacity = readNumber(value.interaction.disabledOpacity, 0.3, 1, `${path}.interaction.disabledOpacity`, issues);
      if (disabledOpacity === null) return null;
      interaction.disabledOpacity = disabledOpacity;
    }
    if ("durationMs" in value.interaction) {
      const durationMs = readNumber(value.interaction.durationMs, 0, 600, `${path}.interaction.durationMs`, issues);
      if (durationMs === null) return null;
      interaction.durationMs = durationMs;
    }
    if ("easing" in value.interaction) {
      const easing = readEnum(value.interaction.easing, EASINGS, `${path}.interaction.easing`, "Easing is not supported.", issues);
      if (!easing) return null;
      interaction.easing = easing as InteractionTreatment["easing"];
    }
    if ("reducedMotion" in value.interaction && value.interaction.reducedMotion !== "respect") {
      issues.push({ path: `${path}.interaction.reducedMotion`, code: "invalid-motion", message: "Reduced motion must be respected." });
      return null;
    }
    patch.interaction = interaction;
  }
  return patch;
}

function readGradient(value: unknown, path: string, issues: TreatmentIssue[]): GradientDefinition | null {
  if (value === null || value === undefined) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-gradient", message: "A gradient must be a structured object." });
    return null;
  }
  if (value.type === "linear") {
    const angle = readNumber(value.angle, 0, 360, `${path}.angle`, issues);
    const stops = readStops(value.stops, path, issues);
    if (angle === null || !stops) return null;
    return { type: "linear", angle, stops };
  }
  if (value.type === "radial") {
    const positionX = readNumber(value.positionX, 0, 100, `${path}.positionX`, issues);
    const positionY = readNumber(value.positionY, 0, 100, `${path}.positionY`, issues);
    const stops = readStops(value.stops, path, issues);
    if (positionX === null || positionY === null || !stops) return null;
    return { type: "radial", positionX, positionY, stops };
  }
  if (value.type === "conic") {
    const angle = readNumber(value.angle, 0, 360, `${path}.angle`, issues);
    const positionX = readNumber(value.positionX, 0, 100, `${path}.positionX`, issues);
    const positionY = readNumber(value.positionY, 0, 100, `${path}.positionY`, issues);
    const stops = readStops(value.stops, path, issues);
    if (angle === null || positionX === null || positionY === null || !stops) return null;
    return { type: "conic", angle, positionX, positionY, stops };
  }
  if (value.type === "mesh") {
    if (!Array.isArray(value.layers) || value.layers.length < 2 || value.layers.length > 4) {
      issues.push({ path: `${path}.layers`, code: "invalid-mesh", message: "A mesh gradient needs two to four layers." });
      return null;
    }
    const layers = [];
    for (let index = 0; index < value.layers.length; index += 1) {
      const layer = readGradient(value.layers[index], `${path}.layers.${index}`, issues);
      if (!layer || layer.type === "mesh" || layer.type === "conic") {
        issues.push({ path: `${path}.layers.${index}`, code: "invalid-mesh-layer", message: "Mesh layers must be linear or radial gradients." });
        return null;
      }
      layers.push(layer);
    }
    return { type: "mesh", layers };
  }
  issues.push({ path, code: "invalid-gradient", message: "Gradient type is not supported." });
  return null;
}

function readStops(value: unknown, path: string, issues: TreatmentIssue[]): GradientStop[] | null {
  if (!Array.isArray(value) || value.length < 2 || value.length > 8) {
    issues.push({ path: `${path}.stops`, code: "invalid-stops", message: "A gradient needs two to eight color stops." });
    return null;
  }
  const stops: GradientStop[] = [];
  for (let index = 0; index < value.length; index += 1) {
    const stop = value[index];
    if (!isRecord(stop)) return null;
    const color = readColor(stop.color, `${path}.stops.${index}.color`, issues);
    const position = readNumber(stop.position, 0, 100, `${path}.stops.${index}.position`, issues);
    if (color === null || position === null) return null;
    stops.push({ color, position });
  }
  return stops;
}

function readRadius(value: unknown, path: string, issues: TreatmentIssue[]): BorderRadius | null {
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-radius", message: "Corner radius must be an object." });
    return null;
  }
  const topLeft = readNumber(value.topLeft, 0, 64, `${path}.topLeft`, issues);
  const topRight = readNumber(value.topRight, 0, 64, `${path}.topRight`, issues);
  const bottomRight = readNumber(value.bottomRight, 0, 64, `${path}.bottomRight`, issues);
  const bottomLeft = readNumber(value.bottomLeft, 0, 64, `${path}.bottomLeft`, issues);
  if (topLeft === null || topRight === null || bottomRight === null || bottomLeft === null) return null;
  return { topLeft, topRight, bottomRight, bottomLeft };
}

function readSides(value: unknown, path: string, issues: TreatmentIssue[]): BorderSides | null {
  if (value === null || value === undefined) return null;
  if (!isRecord(value)) {
    issues.push({ path, code: "invalid-sides", message: "Per-side borders must be an object or null." });
    return null;
  }
  const top = readNumber(value.top, 0, 16, `${path}.top`, issues);
  const right = readNumber(value.right, 0, 16, `${path}.right`, issues);
  const bottom = readNumber(value.bottom, 0, 16, `${path}.bottom`, issues);
  const left = readNumber(value.left, 0, 16, `${path}.left`, issues);
  if (top === null || right === null || bottom === null || left === null) return null;
  return { top, right, bottom, left };
}

function readColor(value: unknown, path: string, issues: TreatmentIssue[]): string | null {
  if (typeof value !== "string" || isUnsafe(value) || !parseColor(value)) {
    issues.push({ path, code: "invalid-color", message: "Color must be a hex or rgb color." });
    return null;
  }
  return value.trim();
}

function readNumber(value: unknown, min: number, max: number, path: string, issues: TreatmentIssue[]): number | null {
  if (typeof value !== "number" || !Number.isFinite(value) || value < min || value > max) {
    issues.push({ path, code: "invalid-number", message: `${path} must be a number from ${min} to ${max}.` });
    return null;
  }
  return value;
}

function readId(value: unknown, path: string, issues: TreatmentIssue[]): string | null {
  if (typeof value !== "string" || !TREATMENT_ID_PATTERN.test(value)) {
    issues.push({ path, code: "invalid-id", message: "Identifier must be a lowercase slug." });
    return null;
  }
  return value;
}

function readEnum(value: unknown, allowed: readonly string[], path: string, message: string, issues: TreatmentIssue[]): string | null {
  if (typeof value !== "string" || !allowed.includes(value)) {
    issues.push({ path, code: "invalid-enum", message });
    return null;
  }
  return value;
}

function collectUnsafe(value: unknown, path: string, issues: TreatmentIssue[]) {
  if (typeof value === "string") {
    if (isUnsafe(value)) issues.push({ path, code: "unsafe-value", message: "Executable or arbitrary CSS values are not allowed." });
    return;
  }
  if (Array.isArray(value)) {
    value.forEach((entry, index) => collectUnsafe(entry, `${path}.${index}`, issues));
    return;
  }
  if (isRecord(value)) {
    for (const [key, entry] of Object.entries(value)) collectUnsafe(entry, `${path}.${key}`, issues);
  }
}

function invalid(issues: readonly TreatmentIssue[]): InvalidTreatment {
  return { ok: false, issues };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
