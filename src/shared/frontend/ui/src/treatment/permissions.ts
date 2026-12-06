import type { EditorId, HoverPreset, TreatmentDefinition } from "./types";

export const ADMIN_APPROVED_PRESET_IDS = [
  "enterprise-minimal",
  "soft-light",
  "minimal-elevation",
  "frosted-glass",
  "midnight-glow",
  "gradient-pro"
] as const;

export const ADMIN_SURFACE_KINDS = ["solid", "translucent", "frosted", "gradient", "raised"] as const;
export const ADMIN_BORDER_STYLES = ["solid", "dashed", "dotted", "transparent", "gradient"] as const;
export const ADMIN_HOVER_PRESETS = ["none", "brighten"] as const satisfies readonly HoverPreset[];

export function presetSelectionIssue(editor: EditorId, presetId: string): string | null {
  if (editor === "studio") return null;
  if ((ADMIN_APPROVED_PRESET_IDS as readonly string[]).includes(presetId)) return null;
  if (presetId.startsWith("custom-")) return "Custom presets stay in Visual Studio. Admin Theme Designer uses approved presets.";
  return "This preset is not approved for the Admin Theme Designer.";
}

export function adminRestrictionIssues(definition: TreatmentDefinition): readonly string[] {
  const issues: string[] = [];
  if (definition.surface.gradient?.type === "mesh" || definition.surface.overlay?.type === "mesh") {
    issues.push("Mesh gradients are not available in the Admin Theme Designer.");
  }
  if (definition.shadow.neumorphic) issues.push("Neumorphism is not available in the Admin Theme Designer.");
  if (definition.decoration.noise) issues.push("Noise and texture overlays are not available in the Admin Theme Designer.");
  if (definition.decoration.shape !== "none") issues.push("Decorative shapes are not available in the Admin Theme Designer.");
  if (definition.border.sides) issues.push("Per-side borders are not available in the Admin Theme Designer.");
  if (definition.surface.backdropBlurPx > 16) issues.push("Admin backdrop blur is limited to 16px.");
  if (definition.surface.elevation > 3) issues.push("Admin elevation is limited to level 3.");
  const motion = [definition.interaction.hover, definition.interaction.focus, definition.interaction.active, definition.interaction.selected];
  if (motion.some((state) => state?.translateY || state?.scale)) {
    issues.push("Transform effects are not available in the Admin Theme Designer.");
  }
  if (!(ADMIN_HOVER_PRESETS as readonly string[]).includes(definition.interaction.hoverPreset)) {
    issues.push("Admin hover is limited to none or brighten.");
  }
  return issues;
}
