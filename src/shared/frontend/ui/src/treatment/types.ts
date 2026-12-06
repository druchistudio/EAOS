export const TREATMENT_SCHEMA_VERSION = 1;

export const TREATMENT_ID_PATTERN = /^[a-z][a-z0-9-]{0,63}$/;

export const COMPONENT_KINDS = ["button", "card", "panel", "dialog", "form", "table", "surface"] as const;
export type ComponentKind = (typeof COMPONENT_KINDS)[number];

export const SURFACE_KINDS = [
  "solid",
  "transparent",
  "translucent",
  "glass",
  "frosted",
  "gradient",
  "layered",
  "raised",
  "inset"
] as const;
export type SurfaceKind = (typeof SURFACE_KINDS)[number];

export const BORDER_STYLES = ["solid", "dashed", "dotted", "gradient", "transparent", "directional"] as const;
export type BorderStyle = (typeof BORDER_STYLES)[number];

export const DECORATION_SHAPES = ["none", "orb", "band", "corner"] as const;
export type DecorationShape = (typeof DECORATION_SHAPES)[number];

export const EASINGS = ["ease", "ease-in", "ease-out", "ease-in-out", "linear"] as const;
export type TreatmentEasing = (typeof EASINGS)[number];

export const HOVER_PRESETS = ["none", "lift", "glow", "brighten", "inset"] as const;
export type HoverPreset = (typeof HOVER_PRESETS)[number];

export const TREATMENT_MODES = ["light", "dark"] as const;
export type TreatmentMode = (typeof TREATMENT_MODES)[number];

export const TREATMENT_VIEWPORTS = ["compact", "regular", "wide"] as const;
export type TreatmentViewport = (typeof TREATMENT_VIEWPORTS)[number];

export const PRESET_CATEGORIES = ["glass", "gradient", "neumorphic", "elevation", "minimal", "custom"] as const;
export type PresetCategory = (typeof PRESET_CATEGORIES)[number];

export interface GradientStop {
  color: string;
  position: number;
}

export interface LinearGradient {
  type: "linear";
  angle: number;
  stops: GradientStop[];
}

export interface RadialGradient {
  type: "radial";
  positionX: number;
  positionY: number;
  stops: GradientStop[];
}

export interface ConicGradient {
  type: "conic";
  angle: number;
  positionX: number;
  positionY: number;
  stops: GradientStop[];
}

export interface MeshGradient {
  type: "mesh";
  layers: (LinearGradient | RadialGradient)[];
}

export type GradientDefinition = LinearGradient | RadialGradient | ConicGradient | MeshGradient;

export interface SurfaceTreatment {
  kind: SurfaceKind;
  backgroundColor: string;
  backgroundOpacity: number;
  gradient: GradientDefinition | null;
  overlay: GradientDefinition | null;
  backdropBlurPx: number;
  highlight: boolean;
  radiusPx: number;
  elevation: number;
}

export interface BorderRadius {
  topLeft: number;
  topRight: number;
  bottomRight: number;
  bottomLeft: number;
}

export interface BorderSides {
  top: number;
  right: number;
  bottom: number;
  left: number;
}

export interface BorderTreatment {
  style: BorderStyle;
  widthPx: number;
  sides: BorderSides | null;
  color: string;
  gradient: GradientDefinition | null;
  radius: BorderRadius;
}

export interface ShadowLayer {
  id: string;
  inset: boolean;
  offsetX: number;
  offsetY: number;
  blur: number;
  spread: number;
  color: string;
  opacity: number;
}

export interface GlowTreatment {
  color: string;
  intensity: number;
  inner: boolean;
  outer: boolean;
}

export interface NeumorphicTreatment {
  mode: "raised" | "inset";
  distance: number;
  blur: number;
  intensity: number;
  angle: number;
  scheme: "light" | "dark" | "auto";
}

export interface ShadowTreatment {
  layers: ShadowLayer[];
  glow: GlowTreatment | null;
  neumorphic: NeumorphicTreatment | null;
}

export interface DecorationTreatment {
  gradientOverlay: GradientDefinition | null;
  noise: boolean;
  noiseOpacity: number;
  innerHighlight: boolean;
  shape: DecorationShape;
  opacity: number;
}

export interface InteractionState {
  backgroundColor?: string;
  backgroundOpacity?: number;
  glowIntensity?: number;
  translateY?: number;
  scale?: number;
}

export interface InteractionTreatment {
  hoverPreset: HoverPreset;
  hover: InteractionState | null;
  focus: InteractionState | null;
  active: InteractionState | null;
  selected: InteractionState | null;
  disabledOpacity: number;
  durationMs: number;
  easing: TreatmentEasing;
  reducedMotion: "respect";
}

export interface TreatmentPatch {
  surface?: Partial<SurfaceTreatment>;
  border?: Partial<BorderTreatment>;
  shadow?: Partial<ShadowTreatment>;
  decoration?: Partial<DecorationTreatment>;
  interaction?: Partial<InteractionTreatment>;
}

export interface TreatmentDefinition {
  schemaVersion: typeof TREATMENT_SCHEMA_VERSION;
  id: string;
  presetId: string | null;
  surface: SurfaceTreatment;
  border: BorderTreatment;
  shadow: ShadowTreatment;
  decoration: DecorationTreatment;
  interaction: InteractionTreatment;
  light: TreatmentPatch | null;
  dark: TreatmentPatch | null;
  responsive: {
    compact: TreatmentPatch | null;
    wide: TreatmentPatch | null;
  };
}

export interface TreatmentIssue {
  path: string;
  code: string;
  message: string;
}

export interface ComponentCapability {
  kind: ComponentKind;
  maxBlur: number;
  maxElevation: number;
  neumorphic: boolean;
  glow: boolean;
  mesh: boolean;
  gradientBorder: boolean;
  decoration: boolean;
  transform: boolean;
}

export const COMPONENT_CAPABILITIES: Readonly<Record<ComponentKind, ComponentCapability>> = {
  button: { kind: "button", maxBlur: 8, maxElevation: 3, neumorphic: false, glow: true, mesh: false, gradientBorder: true, decoration: true, transform: true },
  card: { kind: "card", maxBlur: 24, maxElevation: 5, neumorphic: true, glow: true, mesh: true, gradientBorder: true, decoration: true, transform: true },
  panel: { kind: "panel", maxBlur: 20, maxElevation: 4, neumorphic: true, glow: true, mesh: true, gradientBorder: true, decoration: true, transform: false },
  dialog: { kind: "dialog", maxBlur: 16, maxElevation: 4, neumorphic: false, glow: true, mesh: false, gradientBorder: true, decoration: true, transform: false },
  form: { kind: "form", maxBlur: 0, maxElevation: 1, neumorphic: false, glow: false, mesh: false, gradientBorder: false, decoration: false, transform: false },
  table: { kind: "table", maxBlur: 0, maxElevation: 2, neumorphic: false, glow: false, mesh: false, gradientBorder: true, decoration: false, transform: false },
  surface: { kind: "surface", maxBlur: 24, maxElevation: 5, neumorphic: true, glow: true, mesh: true, gradientBorder: true, decoration: true, transform: true }
};

export interface Preset {
  id: string;
  name: string;
  description: string;
  category: PresetCategory;
  components: ComponentKind[];
  modes: TreatmentMode[];
  thumbnail: { background: string; accent: string };
  page: { light: string; dark: string };
  treatment: TreatmentDefinition;
}

export type EditorId = "studio" | "admin";

export type AdminOverrideKind = "card" | "panel" | "button" | "table" | "form";

export const ADMIN_OVERRIDE_KINDS: AdminOverrideKind[] = ["card", "panel", "button", "table", "form"];
