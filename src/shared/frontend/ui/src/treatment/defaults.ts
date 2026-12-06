import type {
  BorderTreatment,
  DecorationTreatment,
  InteractionTreatment,
  ShadowTreatment,
  SurfaceTreatment,
  TreatmentDefinition,
  TreatmentPatch
} from "./types";
import { TREATMENT_SCHEMA_VERSION } from "./types";

export function defaultSurface(): SurfaceTreatment {
  return {
    kind: "solid",
    backgroundColor: "#ffffff",
    backgroundOpacity: 1,
    gradient: null,
    overlay: null,
    backdropBlurPx: 0,
    highlight: false,
    radiusPx: 12,
    elevation: 1
  };
}

export function defaultBorder(): BorderTreatment {
  return {
    style: "solid",
    widthPx: 1,
    sides: null,
    color: "#e6ebf1",
    gradient: null,
    radius: { topLeft: 12, topRight: 12, bottomRight: 12, bottomLeft: 12 }
  };
}

export function defaultShadow(): ShadowTreatment {
  return { layers: [], glow: null, neumorphic: null };
}

export function defaultDecoration(): DecorationTreatment {
  return {
    gradientOverlay: null,
    noise: false,
    noiseOpacity: 0,
    innerHighlight: false,
    shape: "none",
    opacity: 1
  };
}

export function defaultInteraction(): InteractionTreatment {
  return {
    hoverPreset: "none",
    hover: null,
    focus: null,
    active: null,
    selected: null,
    disabledOpacity: 0.55,
    durationMs: 160,
    easing: "ease-out",
    reducedMotion: "respect"
  };
}

export function defaultTreatment(id: string, presetId: string | null = null): TreatmentDefinition {
  return {
    schemaVersion: TREATMENT_SCHEMA_VERSION,
    id,
    presetId,
    surface: defaultSurface(),
    border: defaultBorder(),
    shadow: defaultShadow(),
    decoration: defaultDecoration(),
    interaction: defaultInteraction(),
    light: null,
    dark: null,
    responsive: { compact: null, wide: null }
  };
}

export function applyPatch(base: TreatmentDefinition, patch: TreatmentPatch | null): TreatmentDefinition {
  if (!patch) return base;
  return {
    ...base,
    surface: patch.surface ? { ...base.surface, ...patch.surface } : base.surface,
    border: patch.border
      ? {
          ...base.border,
          ...patch.border,
          radius: patch.border.radius ? { ...base.border.radius, ...patch.border.radius } : base.border.radius,
          sides: patch.border.sides === undefined ? base.border.sides : patch.border.sides
        }
      : base.border,
    shadow: patch.shadow ? { ...base.shadow, ...patch.shadow } : base.shadow,
    decoration: patch.decoration ? { ...base.decoration, ...patch.decoration } : base.decoration,
    interaction: patch.interaction ? { ...base.interaction, ...patch.interaction } : base.interaction
  };
}

export function cloneTreatment<T>(value: T): T {
  return structuredClone(value);
}
