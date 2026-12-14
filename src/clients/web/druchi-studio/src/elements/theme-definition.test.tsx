import { render } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
  isTypographyScale,
  PROFILE_RADIUS_LENGTHS,
  resolveRoleStyle,
  resolveTheme,
  tokenDictionary,
  TYPOGRAPHY_ROLE_IDS,
  typographyScaleValues,
} from "@eaos/design-tokens";
import { readLegacyTypographyScale } from "../layout/admin-preferences";
import { createDefaultThemeDefinition, presetSelectionIssue, validateDefaultThemeDefinition } from "@eaos/ui/treatment";

const geometry = { width: "248px", height: "48px", padding: "24px", borderWidth: "1px", radius: "6px" };

describe("theme definition profile", () => {
  it("seeds a complete default profile without blocking errors", () => {
    const theme = createDefaultThemeDefinition();
    const validation = validateDefaultThemeDefinition(theme);
    expect(validation.issues.filter((issue) => issue.code !== "ACTIVE_STEP_UNRESOLVED")).toEqual([]);
    expect(validation.ok).toBe(true);
    expect(validation.issues.some((issue) => issue.code === "ACTIVE_STEP_UNRESOLVED")).toBe(true);
    for (const mode of ["light", "dark"] as const) {
      const appearance = theme.appearances[mode];
      for (const palette of Object.values(appearance.palettes)) {
        expect(Object.keys(palette.shades)).toEqual(["50", "100", "200", "300", "400", "500", "600", "700", "800", "900"]);
      }
      for (const roleId of TYPOGRAPHY_ROLE_IDS) {
        expect(appearance.roles[roleId]).toBeTruthy();
        expect(appearance.roles[roleId].size).toBeTruthy();
      }
    }
    expect(theme.appearances.light.layout.topBarHeight).toBe("48px");
    expect(theme.appearances.light.layout.sidebarWidth).toBe("264px");
    expect(theme.appearances.light.layout.sidebarCollapsedWidth).toBe("76px");
    expect(theme.appearances.light.typographyScale).toBe(1);
    expect(theme.appearances.light.visualTreatment.schemaVersion).toBe(1);
    expect(theme.appearances.light.visualTreatment.presetId).toBe("enterprise-minimal");
  });

  it("keeps DEV-003B dictionary literals unless the profile is applied", () => {
    const bare = resolveTheme({ contractVersion: "1", context: "admin", mode: "applied" });
    expect(bare.values["color.primary"]).toBe("#2563eb");
    expect(bare.values["color.accent"]).toBe("#14b8a6");
    expect(bare.values["color.surface"]).toBe("#ffffff");
    expect(bare.values["color.background"]).toBe("#f5f7fb");
    expect(bare.values["color.secondary"]).toBe("#e8eef6");
    expect(bare.values["color.secondaryForeground"]).toBe("#243044");
    expect(bare.values["color.foreground"]).toBe("#111111");
    expect(bare.values["color.mutedForeground"]).toBe("#334155");
    expect(bare.values["color.placeholderForeground"]).toBe("#475569");
    expect(bare.values["color.accentForeground"]).toBe("#ffffff");
    expect(bare.values["radius.sm"]).toBe("6px");
    expect(bare.values["radius.md"]).toBe("12px");
    expect(bare.values["radius.lg"]).toBe("16px");

    const themed = resolveTheme({
      contractVersion: "1",
      context: "admin",
      mode: "applied",
      appearance: createDefaultThemeDefinition().appearances.light
    });
    expect(themed.ok).toBe(true);
    expect(themed.values["color.secondary"]).toBe("#7c3aed");
    expect(themed.values["color.accentForeground"]).toBe("#0f172a");
    expect(themed.values["color.foreground"]).toBe("#111111");
    expect(themed.values["color.mutedForeground"]).toBe("#334155");
    expect(themed.values["color.placeholderForeground"]).toBe("#475569");
    expect(bare.values["color.secondary"]).toBe("#e8eef6");
    expect(tokenDictionary.find((token) => token.key === "color.secondary")?.value).toEqual({ kind: "reference", token: "primitive.color.secondary" });
    expect(tokenDictionary.find((token) => token.key === "primitive.radius.sm")?.value).toEqual({ kind: "radius", value: "6px" });
    expect(PROFILE_RADIUS_LENGTHS.sm).toBe("4px");
    expect(PROFILE_RADIUS_LENGTHS.md).toBe("6px");
  });

  it("accepts the 25 typography scale steps and rejects values off that grid", () => {
    expect(typographyScaleValues()).toHaveLength(25);
    expect(isTypographyScale(0.6)).toBe(true);
    expect(isTypographyScale(1)).toBe(true);
    expect(isTypographyScale(3)).toBe(true);
    expect(isTypographyScale(0.5)).toBe(false);
    expect(isTypographyScale(3.1)).toBe(false);
    expect(isTypographyScale(0.95)).toBe(false);
    expect(isTypographyScale(1.05)).toBe(false);
  });

  it("scales font size and length line-height without changing geometry", () => {
    const theme = createDefaultThemeDefinition();
    const atOne = resolveRoleStyle(theme.appearances.light, "primary-content-text", geometry);
    const doubled = resolveRoleStyle({ ...theme.appearances.light, typographyScale: 2 }, "primary-content-text", geometry);
    expect(atOne?.fontSize).toBe("1rem");
    expect(doubled?.fontSize).toBe("2rem");
    expect(atOne?.lineHeight).toBe(1.5);
    expect(doubled?.lineHeight).toBe(1.5);
    expect(doubled?.width).toBe("248px");
    expect(doubled?.height).toBe(atOne?.height);
    expect(doubled?.padding).toBe(atOne?.padding);
    expect(doubled?.borderWidth).toBe(atOne?.borderWidth);
    expect(doubled?.radius).toBe(atOne?.radius);

    const lengthRole = {
      ...theme.appearances.light,
      roles: {
        ...theme.appearances.light.roles,
        "primary-content-text": { ...theme.appearances.light.roles["primary-content-text"], lineHeight: "1.25rem", inheritsFrom: undefined }
      },
      typographyScale: 2
    };
    expect(resolveRoleStyle(lengthRole, "primary-content-text", geometry)?.lineHeight).toBe("2.5rem");

    const button = resolveRoleStyle(theme.appearances.light, "button-text", geometry);
    const header = resolveRoleStyle(theme.appearances.light, "table-header-text", geometry);
    const cell = resolveRoleStyle(theme.appearances.light, "table-cell-text", geometry);
    const label = resolveRoleStyle({
      ...theme.appearances.light,
      roles: {
        ...theme.appearances.light.roles,
        "form-label-text": { ...theme.appearances.light.roles["form-label-text"], fontWeight: 700, inheritsFrom: undefined }
      }
    }, "form-label-text", geometry);
    expect(button?.fontWeight).toBe(500);
    expect(label?.fontWeight).toBe(700);
    expect(header?.fontSize).not.toBe(cell?.fontSize);

    const missing = createDefaultThemeDefinition();
    const roles: Record<string, unknown> = { ...missing.appearances.light.roles };
    delete roles["button-text"];
    const invalid = validateDefaultThemeDefinition({
      ...missing,
      appearances: {
        ...missing.appearances,
        light: {
          ...missing.appearances.light,
          roles: roles as typeof missing.appearances.light.roles
        }
      }
    });
    expect(invalid.ok).toBe(false);
    expect(invalid.issues.some((issue) => issue.code === "TYPOGRAPHY_ROLE" && issue.path.includes("button-text"))).toBe(true);
  });

  it("keeps Light and Dark as independent copies and does not use the fixed dark surface map", () => {
    const theme = createDefaultThemeDefinition();
    expect(theme.appearances.light.navigation).not.toBe(theme.appearances.dark.navigation);
    const darkPrimary = theme.appearances.dark.palettes.primary.shades["500"];
    (theme.appearances.light.palettes.primary.shades as Record<string, string>)["500"] = "#000000";
    expect(theme.appearances.dark.palettes.primary.shades["500"]).toBe(darkPrimary);
    expect(darkPrimary).not.toBe("#000000");
    const edited = {
      ...theme.appearances.light,
      typographyScale: 2
    };
    expect(edited.typographyScale).toBe(2);
    expect(theme.appearances.dark.typographyScale).toBe(1);
    expect(theme.appearances.dark.semantic.background).toEqual({ source: "hex", value: "#f5f7fb" });
    expect(theme.appearances.dark.semantic.surface).toEqual({ source: "utility", utility: "white" });
    expect(JSON.stringify(theme.appearances.dark.semantic)).not.toContain("#0f1724");
    expect(JSON.stringify(theme.appearances.dark.semantic)).not.toContain("#1a2433");
  });

  it("rejects an admin treatment preset outside the existing allowlist", () => {
    const theme = createDefaultThemeDefinition();
    const glass = {
      ...theme,
      appearances: {
        ...theme.appearances,
        light: {
          ...theme.appearances.light,
          visualTreatment: { ...theme.appearances.light.visualTreatment, presetId: "glass-neon" }
        }
      }
    };
    const validation = validateDefaultThemeDefinition(glass);
    expect(validation.ok).toBe(false);
    expect(validation.issues.some((issue) => issue.code === "TREATMENT_NOT_AUTHORIZED")).toBe(true);
    expect(presetSelectionIssue("studio", "glass-neon")).toBeNull();
  });

  it("does not write admin or studio treatment storage while creating a default theme", () => {
    const setItem = vi.spyOn(Storage.prototype, "setItem");
    createDefaultThemeDefinition();
    const keys = setItem.mock.calls.map((call) => String(call[0]));
    expect(keys).not.toContain("eaos.admin.visualTreatment.v1");
    expect(keys).not.toContain("eaos.studio.visualTreatment.v1");
    expect(keys).not.toContain("theme.admin");
    setItem.mockRestore();
  });

  it("maps legacy typography ids without rounding 0.95 or writing storage", () => {
    const setItem = vi.spyOn(Storage.prototype, "setItem");
    expect(readLegacyTypographyScale({ typographyId: "md" }).scale).toBe(1);
    expect(readLegacyTypographyScale({ typographyId: "lg" })).toEqual({ scale: 1.1, diagnostic: null, legacyId: "lg" });
    expect(readLegacyTypographyScale({ typographyId: "sm" })).toEqual({
      scale: 1,
      diagnostic: "TYPOGRAPHY_SCALE_NOT_ON_STEP",
      legacyId: "sm"
    });
    expect(setItem).not.toHaveBeenCalled();
    setItem.mockRestore();
  });

  it("renders role font size separately from fixed geometry", () => {
    const theme = createDefaultThemeDefinition();
    const first = resolveRoleStyle(theme.appearances.light, "primary-content-text", geometry);
    const second = resolveRoleStyle({ ...theme.appearances.light, typographyScale: 2 }, "primary-content-text", geometry);
    const view = render(
      <div
        data-fixture="true"
        style={{
          fontSize: second?.fontSize,
          width: second?.width,
          height: second?.height,
          padding: second?.padding,
          borderWidth: second?.borderWidth,
          borderRadius: second?.radius
        }}
      />
    );
    const node = view.container.querySelector("[data-fixture='true']");
    if (!(node instanceof HTMLElement)) throw new Error("Missing fixture");
    expect(node.style.fontSize).toBe("2rem");
    expect(node.style.width).toBe("248px");
    expect(node.style.width).toBe(first ? "248px" : "");
    expect(node.style.height).toBe("48px");
    expect(node.style.padding).toBe("24px");
    expect(node.style.borderRadius).toBe("6px");
  });
});
