import { applyPatch, defaultTreatment } from "./defaults";
import type { ComponentKind, Preset, TreatmentPatch } from "./types";
import { validateTreatment } from "./validate";

const glassComponents: ComponentKind[] = ["card", "panel", "dialog", "button", "surface"];
const neutralComponents: ComponentKind[] = ["button", "card", "panel", "dialog", "form", "table", "surface"];
const raisedComponents: ComponentKind[] = ["card", "panel", "surface"];

export const GALLERY_PRESET_IDS = [
  "glass-neon",
  "aurora",
  "frosted-glass",
  "soft-neumorphic",
  "inset-neumorphic",
  "gradient-pro",
  "midnight-glow",
  "minimal-elevation",
  "crystal",
  "enterprise-minimal"
] as const;

interface PresetMeta {
  id: string;
  name: string;
  description: string;
  category: Preset["category"];
  components: ComponentKind[];
  thumbnail: Preset["thumbnail"];
  page: Preset["page"];
}

interface PresetInput extends TreatmentPatch {
  light?: TreatmentPatch | null;
  dark?: TreatmentPatch | null;
  responsive?: { compact?: TreatmentPatch | null; wide?: TreatmentPatch | null };
}

function corners(value: number) {
  return { topLeft: value, topRight: value, bottomRight: value, bottomLeft: value };
}

function stops(pairs: readonly (readonly [string, number])[]) {
  return pairs.map(([color, position]) => ({ color, position }));
}

function preset(meta: PresetMeta, input: PresetInput): Preset {
  const treatment = {
    ...applyPatch(defaultTreatment(`preset-${meta.id}`, meta.id), input),
    light: input.light ?? null,
    dark: input.dark ?? null,
    responsive: {
      compact: input.responsive?.compact ?? null,
      wide: input.responsive?.wide ?? null
    }
  };
  const validated = validateTreatment(treatment);
  if (!validated.ok) {
    throw new Error(`${meta.id}: ${validated.issues.map((issue) => `${issue.path} ${issue.message}`).join(" ")}`);
  }
  return {
    ...meta,
    modes: ["light", "dark"],
    treatment: validated.value
  };
}

export const treatmentPresets: readonly Preset[] = [
  preset({
    id: "glass-neon",
    name: "Glass Neon",
    description: "Glass surface, gradient border, and ambient cyan glow.",
    category: "glass",
    components: glassComponents,
    thumbnail: { background: "#0b1220", accent: "#22d3ee" },
    page: { light: "#e8eef8", dark: "#070b14" }
  }, {
    surface: { kind: "glass", backgroundColor: "#0b1220", backgroundOpacity: 0.62, backdropBlurPx: 16, highlight: true, radiusPx: 18, elevation: 0 },
    border: { style: "gradient", widthPx: 2, color: "#22d3ee", radius: corners(18), gradient: { type: "linear", angle: 135, stops: stops([["#22d3ee", 0], ["#c084fc", 100]]) } },
    shadow: { glow: { color: "#22d3ee", intensity: 0.72, inner: false, outer: true } },
    decoration: { shape: "orb", innerHighlight: true, opacity: 0.9 },
    interaction: { hoverPreset: "glow", hover: { translateY: -1, glowIntensity: 0.95 } },
    light: { surface: { backgroundOpacity: 0.9 }, decoration: { opacity: 0.55 } },
    dark: { surface: { backgroundOpacity: 0.78 }, shadow: { glow: { color: "#22d3ee", intensity: 0.9, inner: false, outer: true } } },
    responsive: { compact: { surface: { backdropBlurPx: 8 } } }
  }),
  preset({
    id: "aurora",
    name: "Aurora",
    description: "Dark gradient surface with a colored glow and translucent edge.",
    category: "gradient",
    components: glassComponents,
    thumbnail: { background: "#0b1020", accent: "#2dd4bf" },
    page: { light: "#e7eefb", dark: "#070b14" }
  }, {
    surface: {
      kind: "gradient",
      backgroundColor: "#0b1020",
      backgroundOpacity: 0.92,
      radiusPx: 18,
      elevation: 0,
      gradient: { type: "linear", angle: 160, stops: stops([["#0b1020", 0], ["#312e81", 48], ["#0f766e", 100]]) }
    },
    border: { style: "solid", widthPx: 1, color: "#2dd4bf", radius: corners(18) },
    shadow: { glow: { color: "#2dd4bf", intensity: 0.55, inner: false, outer: true } },
    decoration: { shape: "orb", opacity: 0.75 },
    interaction: { hoverPreset: "glow", hover: { glowIntensity: 0.8 } },
    dark: { shadow: { glow: { color: "#5eead4", intensity: 0.7, inner: false, outer: true } } }
  }),
  preset({
    id: "frosted-glass",
    name: "Frosted Glass",
    description: "Blurred translucent surface with a subtle border.",
    category: "glass",
    components: glassComponents,
    thumbnail: { background: "#f8fbff", accent: "#94a3b8" },
    page: { light: "#dbe7f5", dark: "#0f1724" }
  }, {
    surface: { kind: "frosted", backgroundColor: "#ffffff", backgroundOpacity: 0.72, backdropBlurPx: 18, highlight: true, radiusPx: 16, elevation: 2 },
    border: { style: "solid", widthPx: 1, color: "#ffffff", radius: corners(16) },
    interaction: { hoverPreset: "lift", hover: { translateY: -1 } },
    dark: { surface: { backgroundColor: "#0f172a", backgroundOpacity: 0.55 }, border: { color: "#334155" } },
    responsive: { compact: { surface: { backdropBlurPx: 6, radiusPx: 12 } }, wide: { surface: { radiusPx: 20 } } }
  }),
  preset({
    id: "soft-neumorphic",
    name: "Soft Neumorphic",
    description: "Raised surface with a soft dual shadow.",
    category: "neumorphic",
    components: raisedComponents,
    thumbnail: { background: "#e6eef6", accent: "#94a3b8" },
    page: { light: "#e6eef6", dark: "#1e293b" }
  }, {
    surface: { kind: "raised", backgroundColor: "#e6eef6", backgroundOpacity: 1, radiusPx: 18, elevation: 0 },
    border: { style: "transparent", widthPx: 0, color: "#e6eef6", radius: corners(18) },
    shadow: { neumorphic: { mode: "raised", distance: 7, blur: 16, intensity: 0.72, angle: 135, scheme: "light" } },
    dark: {
      surface: { backgroundColor: "#1e293b" },
      shadow: { neumorphic: { mode: "raised", distance: 7, blur: 16, intensity: 0.8, angle: 135, scheme: "dark" } }
    }
  }),
  preset({
    id: "inset-neumorphic",
    name: "Inset Neumorphic",
    description: "Inset surface with inner dual shadows.",
    category: "neumorphic",
    components: raisedComponents,
    thumbnail: { background: "#e6eef6", accent: "#64748b" },
    page: { light: "#e6eef6", dark: "#1e293b" }
  }, {
    surface: { kind: "inset", backgroundColor: "#e6eef6", backgroundOpacity: 1, radiusPx: 18, elevation: 0 },
    border: { style: "transparent", widthPx: 0, color: "#e6eef6", radius: corners(18) },
    shadow: { neumorphic: { mode: "inset", distance: 6, blur: 12, intensity: 0.7, angle: 135, scheme: "light" } },
    dark: {
      surface: { backgroundColor: "#1e293b" },
      shadow: { neumorphic: { mode: "inset", distance: 6, blur: 12, intensity: 0.8, angle: 135, scheme: "dark" } }
    }
  }),
  preset({
    id: "gradient-pro",
    name: "Gradient Pro",
    description: "Gradient background with a matching gradient border.",
    category: "gradient",
    components: ["card", "panel", "button", "dialog", "surface"],
    thumbnail: { background: "#2563eb", accent: "#14b8a6" },
    page: { light: "#f5f7fb", dark: "#0f1724" }
  }, {
    surface: {
      kind: "gradient",
      backgroundColor: "#2563eb",
      backgroundOpacity: 1,
      radiusPx: 16,
      elevation: 2,
      gradient: { type: "linear", angle: 120, stops: stops([["#2563eb", 0], ["#0f766e", 100]]) }
    },
    border: { style: "gradient", widthPx: 2, color: "#bfdbfe", radius: corners(16), gradient: { type: "linear", angle: 120, stops: stops([["#bfdbfe", 0], ["#99f6e4", 100]]) } },
    interaction: { hoverPreset: "lift", hover: { translateY: -1 } },
    dark: { surface: { gradient: { type: "linear", angle: 120, stops: stops([["#1d4ed8", 0], ["#115e59", 100]]) } } }
  }),
  preset({
    id: "midnight-glow",
    name: "Midnight Glow",
    description: "Dark surface with violet and cyan glow.",
    category: "elevation",
    components: glassComponents,
    thumbnail: { background: "#0b1020", accent: "#8b5cf6" },
    page: { light: "#eef2ff", dark: "#070b14" }
  }, {
    surface: { kind: "solid", backgroundColor: "#0b1020", backgroundOpacity: 1, radiusPx: 16, elevation: 0 },
    border: { style: "solid", widthPx: 1, color: "#312e81", radius: corners(16) },
    shadow: {
      layers: [{ id: "cyan", inset: false, offsetX: 0, offsetY: 0, blur: 22, spread: 0, color: "#22d3ee", opacity: 0.45 }],
      glow: { color: "#8b5cf6", intensity: 0.75, inner: false, outer: true }
    },
    interaction: { hoverPreset: "glow", hover: { glowIntensity: 0.95 } },
    dark: { shadow: { glow: { color: "#a78bfa", intensity: 0.9, inner: false, outer: true } } }
  }),
  preset({
    id: "minimal-elevation",
    name: "Minimal Elevation",
    description: "Solid surface with a restrained shadow.",
    category: "elevation",
    components: neutralComponents,
    thumbnail: { background: "#ffffff", accent: "#cbd5e1" },
    page: { light: "#f5f7fb", dark: "#0f1724" }
  }, {
    surface: { kind: "solid", backgroundColor: "#ffffff", backgroundOpacity: 1, radiusPx: 12, elevation: 2 },
    border: { style: "solid", widthPx: 1, color: "#e6ebf1", radius: corners(12) },
    interaction: { hoverPreset: "lift", hover: { translateY: -1 } },
    dark: { surface: { backgroundColor: "#1a2433" }, border: { color: "#334155" } }
  }),
  preset({
    id: "crystal",
    name: "Crystal",
    description: "Translucent surface with an inner highlight and blur.",
    category: "glass",
    components: glassComponents,
    thumbnail: { background: "#f8fbff", accent: "#93c5fd" },
    page: { light: "#dbeafe", dark: "#0f1724" }
  }, {
    surface: { kind: "translucent", backgroundColor: "#ffffff", backgroundOpacity: 0.42, backdropBlurPx: 12, highlight: true, radiusPx: 18, elevation: 1 },
    border: { style: "solid", widthPx: 1, color: "#ffffff", radius: corners(18) },
    shadow: { glow: { color: "#ffffff", intensity: 0.55, inner: true, outer: false } },
    decoration: { innerHighlight: true, opacity: 1 },
    dark: { surface: { backgroundColor: "#0f172a", backgroundOpacity: 0.46 }, border: { color: "#334155" }, shadow: { glow: { color: "#93c5fd", intensity: 0.4, inner: true, outer: false } } },
    responsive: { compact: { surface: { backdropBlurPx: 6 } } }
  }),
  preset({
    id: "aurora-mesh",
    name: "Aurora Mesh",
    description: "Layered radial gradients with soft color transitions.",
    category: "gradient",
    components: ["card", "panel", "surface"],
    thumbnail: { background: "#312e81", accent: "#f0abfc" },
    page: { light: "#eef2ff", dark: "#0b1020" }
  }, {
    surface: {
      kind: "gradient",
      backgroundColor: "#1e1b4b",
      backgroundOpacity: 1,
      radiusPx: 18,
      elevation: 1,
      gradient: {
        type: "mesh",
        layers: [
          { type: "radial", positionX: 15, positionY: 10, stops: stops([["#f0abfc", 0], ["#312e81", 70]]) },
          { type: "radial", positionX: 90, positionY: 20, stops: stops([["#67e8f9", 0], ["#1e1b4b", 68]]) },
          { type: "linear", angle: 180, stops: stops([["#1e1b4b", 0], ["#0f766e", 100]]) }
        ]
      }
    },
    border: { style: "solid", widthPx: 0, color: "#312e81", radius: corners(18) },
    dark: { surface: { backgroundColor: "#0b1020" } }
  }),
  preset({
    id: "enterprise-minimal",
    name: "Enterprise Minimal",
    description: "Neutral surface with a restrained border and elevation.",
    category: "minimal",
    components: neutralComponents,
    thumbnail: { background: "#ffffff", accent: "#2563eb" },
    page: { light: "#f5f7fb", dark: "#0f1724" }
  }, {
    surface: { kind: "solid", backgroundColor: "#ffffff", backgroundOpacity: 1, radiusPx: 10, elevation: 1 },
    border: { style: "solid", widthPx: 1, color: "#d5deea", radius: corners(10) },
    interaction: { hoverPreset: "brighten", hover: { backgroundColor: "#f8fafc", backgroundOpacity: 1 } },
    dark: { surface: { backgroundColor: "#1a2433" }, border: { color: "#3d4d66" }, interaction: { hover: { backgroundColor: "#243044", backgroundOpacity: 1 } } }
  }),
  preset({
    id: "soft-light",
    name: "Soft Light",
    description: "Pale surface, a subtle gradient, and soft elevation.",
    category: "minimal",
    components: neutralComponents,
    thumbnail: { background: "#f8fbff", accent: "#bfdbfe" },
    page: { light: "#f8fbff", dark: "#111827" }
  }, {
    surface: {
      kind: "gradient",
      backgroundColor: "#f8fbff",
      backgroundOpacity: 1,
      radiusPx: 16,
      elevation: 2,
      gradient: { type: "linear", angle: 180, stops: stops([["#ffffff", 0], ["#e7eefb", 100]]) }
    },
    border: { style: "solid", widthPx: 1, color: "#e6ebf1", radius: corners(16) },
    interaction: { hoverPreset: "lift", hover: { translateY: -1 } },
    dark: {
      surface: { backgroundColor: "#1a2433", gradient: { type: "linear", angle: 180, stops: stops([["#1a2433", 0], ["#111827", 100]]) } },
      border: { color: "#334155" }
    }
  })
];

const presetIndex = new Map(treatmentPresets.map((preset) => [preset.id, preset]));

export function listPresets(): readonly Preset[] {
  return treatmentPresets;
}

export function findPreset(id: string): Preset | null {
  return presetIndex.get(id) ?? null;
}
