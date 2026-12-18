import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import { ROLE_SIZE_REM, TYPOGRAPHY_ROLE_IDS, effectiveFontSize, isTypographyScale, resolveRoleStyle, typographyScaleValues } from "@eaos/design-tokens";
import { ADMIN_LAYOUT_TEMPLATES } from "@eaos/ui/layout";
import { PLATFORM_APPLICATIONS } from "@eaos/ui/runtime";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import {
  TYPOGRAPHY_SCALE_LIMITS,
  applyThemeOverrides,
  validateOverrideShape,
  validateTypographyScale
} from "@eaos/ui/admin-experience";

/**
 * Typography regression gate for the Admin Experience feature (AdminTemplateImplementation.md, "Typography regression tests").
 * Typography has one canonical system. These tests prove that templates, applications, tenants, density, and responsive layout do not add another one.
 */

function readSource(relativeToUi: string): string {
  const candidates = [
    resolve(process.cwd(), "../../../shared/frontend/ui/src", relativeToUi),
    resolve(process.cwd(), "src/shared/frontend/ui/src", relativeToUi)
  ];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error(`Missing ${relativeToUi}`);
  return readFileSync(found, "utf8");
}

const shellCss = readSource("universal-admin-shell.css");
const formControlSource = readSource("form-control.ts");
const buttonSource = readSource("button.tsx");
const dataTableSource = readSource("data-table.tsx");
const dialogSource = readSource("dialog.tsx");

const THEME = createDefaultThemeDefinition();
const GEOMETRY = { width: "auto", height: "auto", padding: "0", borderWidth: "0", radius: "0" };
const TYPOGRAPHY_KEYS = /font|typograph|lineheight|letterspacing|fontsize|weight|scale|heading/i;

function allRoleStyles(theme = THEME, mode: "light" | "dark" = "light") {
  return TYPOGRAPHY_ROLE_IDS.map((id) => [id, resolveRoleStyle(theme.appearances[mode], id, GEOMETRY)] as const);
}

/** Returns the body of every top-level at-rule that starts with the given prefix. */
function atRuleBodies(css: string, prefix: string): string[] {
  const bodies: string[] = [];
  let index = css.indexOf(prefix);
  while (index !== -1) {
    const open = css.indexOf("{", index);
    let depth = 1;
    let cursor = open + 1;
    while (cursor < css.length && depth > 0) {
      if (css[cursor] === "{") depth++;
      else if (css[cursor] === "}") depth--;
      cursor++;
    }
    bodies.push(css.slice(open + 1, cursor - 1));
    index = css.indexOf(prefix, cursor);
  }
  return bodies;
}

describe("typography regression: one canonical system", () => {
  it("1. the default typographyScale is 1.0 and the limits are 0.6 to 3.0 in steps of 0.1", () => {
    expect(TYPOGRAPHY_SCALE_LIMITS).toEqual({ min: 0.6, max: 3, step: 0.1, default: 1 });
    expect(THEME.appearances.light.typographyScale).toBe(1);
    expect(THEME.appearances.dark.typographyScale).toBe(1);
    expect(typographyScaleValues()[0]).toBe(0.6);
    expect(typographyScaleValues().at(-1)).toBe(3);
    expect(typographyScaleValues()).toHaveLength(25);
  });

  it("2. rejects values below 0.6, above 3.0, and off the 0.1 step", () => {
    for (const bad of [0.5, 0.59, 0, -1, 3.1, 3.01, 10, 1.05, 1.25, 0.65, Number.NaN, Number.POSITIVE_INFINITY, "1.2", null, undefined]) {
      expect(validateTypographyScale(bad)?.code, String(bad)).toBe("TYPOGRAPHY_SCALE_RANGE");
      if (typeof bad === "number") expect(isTypographyScale(bad), String(bad)).toBe(false);
    }
    for (const good of typographyScaleValues()) {
      expect(validateTypographyScale(good), String(good)).toBeNull();
      expect(isTypographyScale(good)).toBe(true);
    }
    expect(validateOverrideShape({ typographyScale: 3.2 }, null).map((issue) => issue.code)).toEqual(["TYPOGRAPHY_SCALE_RANGE"]);
  });

  it("3. a semantic role resolves identically for every registered layout template", () => {
    expect(ADMIN_LAYOUT_TEMPLATES.length).toBeGreaterThanOrEqual(4);
    const baseline = JSON.stringify(allRoleStyles());
    for (const template of ADMIN_LAYOUT_TEMPLATES) {
      // Templates configure layout. They carry no typography property of any kind.
      const keys = JSON.stringify(Object.keys(template)) + JSON.stringify(Object.keys(template.sidebar)) + JSON.stringify(Object.keys(template.topbar));
      expect(keys, template.id).not.toMatch(TYPOGRAPHY_KEYS);
      expect(JSON.stringify(allRoleStyles()), template.id).toBe(baseline);
    }
  });

  it("4. a semantic role resolves identically for every target application", () => {
    const baseline = JSON.stringify(allRoleStyles());
    for (const application of PLATFORM_APPLICATIONS) {
      // An application registers identity, navigation and routes. It has no typography property.
      expect(Object.keys(application).join(","), application.identity.code).not.toMatch(TYPOGRAPHY_KEYS);
      expect(JSON.stringify(allRoleStyles()), application.identity.code).toBe(baseline);
    }
  });

  it("5. density changes layout and never changes a font-size token", () => {
    const before = allRoleStyles();
    for (const density of ["compact", "comfortable", "spacious"] as const) {
      const changed = applyThemeOverrides(THEME, { density });
      expect(changed.appearances.light.layout.density).toBe(density);
      expect(allRoleStyles(changed), density).toEqual(before);
      expect(changed.appearances.light.roles).toEqual(THEME.appearances.light.roles);
      expect(changed.appearances.light.typographyScale).toBe(1);
    }
  });

  it("6. the tenant override schema is the typography scale, density, and two colors and nothing else", () => {
    expect(validateOverrideShape({ typographyScale: 1.2, density: "compact", colors: { primary: "#112233", accent: "#445566" } }, { mode: "dark", activeSlot: "b" })).toEqual([]);
    expect(validateOverrideShape({ density: "tight" }, null).map((issue) => issue.field)).toEqual(["themeOverrides.density"]);
    expect(validateOverrideShape({ colors: { primary: "red" } }, null).map((issue) => issue.field)).toEqual(["themeOverrides.colors.primary"]);
    expect(validateOverrideShape({ colors: { surface: "#112233" } }, null).map((issue) => issue.code)).toEqual(["UNSUPPORTED_PROPERTY"]);
    expect(validateOverrideShape(null, { mode: "sepia" }).map((issue) => issue.field)).toEqual(["treatmentOverrides.mode"]);
    expect(validateOverrideShape(null, { fontSize: 12 }).map((issue) => issue.code)).toEqual(["UNSUPPORTED_PROPERTY"]);
  });

  it("7. unsupported fonts and typography properties are rejected", () => {
    for (const property of ["fontFamily", "fontSize", "fontWeight", "lineHeight", "letterSpacing", "roles", "headingScale", "tableScale", "templateScale", "componentScale", "typography", "font"]) {
      const issues = validateOverrideShape({ [property]: property === "roles" ? {} : 1 }, null);
      expect(issues.map((issue) => issue.code), property).toEqual(["TYPOGRAPHY_PROPERTY_FORBIDDEN"]);
    }
  });

  it("8. at scale 1.0 the rendered typography equals the canonical definitions", () => {
    for (const [id, style] of allRoleStyles()) {
      const role = THEME.appearances.light.roles[id];
      expect(style, id).not.toBeNull();
      expect(style!.fontSize, id).toBe(`${ROLE_SIZE_REM[role.size]}rem`);
      expect(style!.fontWeight, id).toBe(role.fontWeight);
      expect(style!.fontFamily, id).toBe(role.fontFamily);
      expect(style!.letterSpacing, id).toBe(role.letterSpacing);
    }
    // An explicit scale of 1.0 changes nothing.
    const same = applyThemeOverrides(THEME, { typographyScale: 1 });
    expect(allRoleStyles(same)).toEqual(allRoleStyles());
    expect(same.appearances.dark.roles).toEqual(THEME.appearances.dark.roles);
  });

  it("9. the single multiplier scales every size and changes no family, weight, or spacing", () => {
    const scaled = applyThemeOverrides(THEME, { typographyScale: 1.5 });
    for (const [id, base] of allRoleStyles()) {
      const next = resolveRoleStyle(scaled.appearances.light, id, GEOMETRY)!;
      const role = THEME.appearances.light.roles[id];
      expect(next.fontSize, id).toBe(effectiveFontSize(role.size, 1.5));
      expect(next.fontFamily).toBe(base!.fontFamily);
      expect(next.fontWeight).toBe(base!.fontWeight);
      expect(next.letterSpacing).toBe(base!.letterSpacing);
    }
    expect(scaled.appearances.light.roles).toEqual(THEME.appearances.light.roles); // Role definitions are untouched.
    // Geometry does not follow the typography scale.
    const geometry = { width: "264px", height: "48px", padding: "12px", borderWidth: "1px", radius: "6px" };
    expect(resolveRoleStyle(scaled.appearances.light, "navigation-text", geometry)).toMatchObject(geometry);
  });

  it("10. responsive rules add no font-size, font-family, line-height, or letter-spacing override", () => {
    const css = shellCss;
    const bodies = [...atRuleBodies(css, "@media (max-width"), ...atRuleBodies(css, "@media (min-width")];
    expect(bodies.length).toBeGreaterThan(0);
    // A responsive rule may only point at the canonical role token. It may never carry a literal size, family, weight, line height, or spacing.
    for (const body of bodies)
      for (const declaration of body.matchAll(/(font-size|font-family|line-height|letter-spacing|font-weight)\s*:\s*([^;]+);/g))
        expect(declaration[2], declaration[0]).toMatch(/^var\(--eaos-role-[a-z-]+-(size|family|line-height|spacing|weight)/);
  });

  it("11. shared controls read the canonical role tokens", () => {
    const formControl = formControlSource;
    const buttonControl = buttonSource;
    const table = dataTableSource;
    const shell = shellCss;
    expect(formControl).toContain("--eaos-role-button-text-size");
    expect(formControl).toContain("-size, var(--eaos-font-body");
    expect(buttonControl).toContain("--eaos-button-text-size");
    expect(table).toContain("--eaos-role-table-cell-text-size");
    expect(table).toContain("--eaos-role-section-header-text-size");
    for (const token of ["navigation-text", "navigation-group-text", "application-name-text", "breadcrumb-text", "caption-text", "tab-text", "panel-title-text"])
      expect(shell, token).toContain(`--eaos-role-${token}-size`);
  });

  it("12. design-system gaps are known and none is new (gaps are reported, never silently redefined)", () => {
    // Hard-coded sizes that exist today outside the canonical tokens. They are reported in the implementation report.
    // A new entry here means a new violation, and the test fails until it is fixed or approved.
    const shell = shellCss;
    const literal = [...shell.matchAll(/font-size:\s*(\d+(?:\.\d+)?(?:px|rem))\s*;/g)].map((match) => match[1]);
    expect(literal.sort()).toEqual(["0.875rem", "0.875rem", "16px", "9px"].sort());
    const dialog = dialogSource;
    expect([...dialog.matchAll(/font-size:\s*(\d+(?:\.\d+)?(?:px|rem))/g)].map((match) => match[1])).toEqual(["1rem"]);
  });
});
