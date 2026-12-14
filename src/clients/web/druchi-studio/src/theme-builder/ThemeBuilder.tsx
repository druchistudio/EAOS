import { useEffect, useMemo, useRef, useState } from "react";
import {
  PALETTE_IDS,
  ROLE_SIZE_KEYS,
  SHADE_KEYS,
  effectiveFontSize,
  resolveThemeColor,
  type ThemeAppearanceProfile,
  type ThemeColor,
  type ThemeDefinition,
  type TypographyRoleId
} from "@eaos/design-tokens";
import { Button, DataTable, Input, ThemeProvider } from "@eaos/ui";
import { createDefaultThemeDefinition, validateDefaultThemeDefinition } from "@eaos/ui/treatment";
import { useOptionalAdminLayout } from "../layout/admin-layout-context";
import { applyShadeFamily, generateShadeFamily, parseHex } from "./color";
import { contrastRatio } from "./contrast";
import { SESSION_FALLBACK_THEME_ID, deletionDecision, themeAfterDeletion, type SessionOperation } from "./theme-delete";
import { workingVersion } from "./theme-catalogue";
import {
  cloneTheme,
  editAppearance,
  resolvedSemantic,
  setDensity,
  setElevation,
  setMotion,
  setPaletteShade,
  setPaletteShades,
  setRole,
  setSemanticColor,
  setTypographyScale,
  withReadableDarkProfile,
  type AppearanceMutator,
  type EditableAppearance
} from "./theme-edits";
import "./theme-builder.css";

type PaletteId = (typeof PALETTE_IDS)[number];
type ShadeKey = (typeof SHADE_KEYS)[number];
type ThemeDraft = ThemeDefinition<unknown>;
type Customize =
  | "Brand Palettes"
  | "Status Colors"
  | "Semantic Colors"
  | "Navigation"
  | "Components"
  | "Typography"
  | "Density and Geometry"
  | "Motion and Elevation"
  | "Validation and Accessibility";

const customizeOptions: readonly Customize[] = [
  "Brand Palettes",
  "Status Colors",
  "Semantic Colors",
  "Navigation",
  "Components",
  "Typography",
  "Density and Geometry",
  "Motion and Elevation",
  "Validation and Accessibility"
];

const familyLabel: Record<PaletteId, string> = {
  primary: "Primary",
  secondary: "Secondary",
  accent: "Accent",
  neutral: "Neutral",
  custom: "Highlight"
};

const statusFields = [
  { name: "Success", background: "successBackground", foreground: "successForeground", border: "successBorder" },
  { name: "Warning", background: "warningBackground", foreground: "warningForeground", border: "warningBorder" },
  { name: "Error / Danger", background: "errorBackground", foreground: "errorForeground", border: "errorBorder" },
  { name: "Info", background: "infoBackground", foreground: "infoForeground", border: "infoBorder" }
] as const;

const semanticGroups = [
  { title: "Base colors", hint: "Main surfaces and brand pairs.", keys: ["primary", "primaryForeground", "secondary", "secondaryForeground", "accent", "accentForeground", "surface", "surfaceForeground", "background", "foreground"] },
  { title: "Supporting colors", hint: "Muted text, borders, focus, and selection.", keys: ["mutedBackground", "mutedForeground", "border", "subtleBorder", "ring", "disabledForeground", "placeholderForeground", "overlay", "selectionBackground", "selectionForeground"] }
] as const;

const semanticHint: Record<string, string> = {
  primary: "Main brand color used by primary actions and emphasis.",
  background: "Page background behind the admin content.",
  foreground: "Default text color on the page background.",
  surface: "Card and panel surface.",
  surfaceForeground: "Text on cards and panels."
};

const roleGroups: readonly { name: string; ids: readonly TypographyRoleId[] }[] = [
  { name: "Application and navigation", ids: ["application-name-text", "navigation-text", "navigation-group-text", "breadcrumb-text"] },
  { name: "Page headings and descriptions", ids: ["page-header-text", "page-description-text"] },
  { name: "Group headings", ids: ["section-header-text", "section-description-text"] },
  { name: "Content text", ids: ["primary-content-text", "secondary-content-text"] },
  { name: "Cards and panels", ids: ["card-title-text", "card-description-text", "panel-title-text"] },
  { name: "Buttons and controls", ids: ["button-text", "form-label-text", "input-text", "placeholder-text"] },
  { name: "Tables and data", ids: ["table-header-text", "table-cell-text", "badge-text"] },
  { name: "Supporting text", ids: ["helper-text", "caption-text", "footer-status-text", "tooltip-text", "tab-text"] }
];

const contrastPairs: readonly { name: string; read: (appearance: ThemeAppearanceProfile) => readonly [string | null, string | null] }[] = [
  { name: "primaryForeground on primary", read: (appearance) => [resolvedSemantic(appearance, "primaryForeground"), resolvedSemantic(appearance, "primary")] },
  { name: "secondaryForeground on secondary", read: (appearance) => [resolvedSemantic(appearance, "secondaryForeground"), resolvedSemantic(appearance, "secondary")] },
  { name: "accentForeground on accent", read: (appearance) => [resolvedSemantic(appearance, "accentForeground"), resolvedSemantic(appearance, "accent")] },
  { name: "surfaceForeground on surface", read: (appearance) => [resolvedSemantic(appearance, "surfaceForeground"), resolvedSemantic(appearance, "surface")] },
  { name: "foreground on background", read: (appearance) => [resolvedSemantic(appearance, "foreground"), resolvedSemantic(appearance, "background")] },
  { name: "successForeground on successBackground", read: (appearance) => [resolvedSemantic(appearance, "successForeground"), resolvedSemantic(appearance, "successBackground")] },
  { name: "warningForeground on warningBackground", read: (appearance) => [resolvedSemantic(appearance, "warningForeground"), resolvedSemantic(appearance, "warningBackground")] },
  { name: "errorForeground on errorBackground", read: (appearance) => [resolvedSemantic(appearance, "errorForeground"), resolvedSemantic(appearance, "errorBackground")] },
  { name: "infoForeground on infoBackground", read: (appearance) => [resolvedSemantic(appearance, "infoForeground"), resolvedSemantic(appearance, "infoBackground")] },
  { name: "mutedForeground on mutedBackground", read: (appearance) => [resolvedSemantic(appearance, "mutedForeground"), resolvedSemantic(appearance, "mutedBackground")] },
  { name: "placeholderForeground on surface", read: (appearance) => [resolvedSemantic(appearance, "placeholderForeground"), resolvedSemantic(appearance, "surface")] },
  { name: "sidebar foreground on sidebar background", read: (appearance) => [resolveThemeColor(appearance, appearance.navigation.sidebar.foreground), resolveThemeColor(appearance, appearance.navigation.sidebar.background)] },
  { name: "sidebar selected foreground on selected background", read: (appearance) => [resolveThemeColor(appearance, appearance.navigation.sidebar.selectedForeground), resolveThemeColor(appearance, appearance.navigation.sidebar.selectedBackground)] },
  { name: "top bar foreground on top bar background", read: (appearance) => [resolveThemeColor(appearance, appearance.navigation.topBar.foreground), resolveThemeColor(appearance, appearance.navigation.topBar.background)] },
  { name: "right panel foreground on right panel background", read: (appearance) => [resolveThemeColor(appearance, appearance.navigation.rightPanel.foreground), resolveThemeColor(appearance, appearance.navigation.rightPanel.background)] },
  { name: "footer foreground on footer background", read: (appearance) => [resolveThemeColor(appearance, appearance.navigation.footer.foreground), resolveThemeColor(appearance, appearance.navigation.footer.background)] },
  { name: "input foreground on input background", read: (appearance) => [resolveThemeColor(appearance, appearance.components.inputForeground), resolveThemeColor(appearance, appearance.components.inputBackground)] }
];

function editorTheme(): ThemeDraft {
  return withReadableDarkProfile(cloneTheme(createDefaultThemeDefinition()));
}

export function ThemeBuilder() {
  const [themes, setThemes] = useState<ThemeDraft[]>(() => [editorTheme()]);
  const [activeId, setActiveId] = useState(themes[0]?.themeId ?? "");
  const [customize, setCustomize] = useState<Customize>("Brand Palettes");
  const [paletteId, setPaletteId] = useState<PaletteId>("primary");
  const [locks, setLocks] = useState<ReadonlySet<string>>(new Set());
  const [overwrite, setOverwrite] = useState(false);
  const [proposal, setProposal] = useState<Record<ShadeKey, string> | null>(null);
  const [roleId, setRoleId] = useState<TypographyRoleId>("page-header-text");
  const [importText, setImportText] = useState("");
  const [importMessage, setImportMessage] = useState("");
  const [replaceConfirmed, setReplaceConfirmed] = useState(false);
  const [transferOpen, setTransferOpen] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [sessionNote, setSessionNote] = useState("");
  const [inspectedVersion, setInspectedVersion] = useState<number | null>(null);
  const operationRef = useRef<SessionOperation>(null);
  const runtime = useOptionalAdminLayout();
  const catalogue = runtime?.themeCatalogue;
  const editing: EditableAppearance = runtime?.appearance === "dark" ? "dark" : "light";
  const theme = themes.find((item) => item.themeId === activeId) ?? themes[0];
  const appearance = theme?.appearances[editing];
  const validation = useMemo(() => (theme ? validateDefaultThemeDefinition(theme as never) : null), [theme]);
  const serverTheme = catalogue?.online && theme ? catalogue.theme(theme.themeId) : null;
  const serverVersion = serverTheme ? workingVersion(serverTheme) : null;
  const inspected = serverTheme && inspectedVersion !== null ? serverTheme.versions.find((version) => version.versionNumber === inspectedVersion) ?? null : null;

  useEffect(() => {
    if (!catalogue?.online || dirty || catalogue.themes.length === 0) return;
    const next = catalogue.themes.flatMap((item) => {
      const version = item.themeKey === activeId && inspectedVersion !== null
        ? item.versions.find((entry) => entry.versionNumber === inspectedVersion) ?? workingVersion(item)
        : workingVersion(item);
      return version ? [version.definition] : [];
    });
    if (next.length === 0) return;
    setThemes(next);
    setActiveId((current) => next.some((item) => item.themeId === current) ? current : next[0].themeId);
  }, [activeId, catalogue?.online, catalogue?.revision, catalogue?.themes, dirty, inspectedVersion]);

  function update(next: ThemeDraft, clean = false) {
    if (locked) return;
    setThemes((current) => current.map((item) => (item.themeId === next.themeId ? next : item)));
    setDirty(!clean);
    if (!clean) setSessionNote("");
  }

  async function saveDraft() {
    if (!theme) return;
    if (!catalogue?.online) {
      update({ ...theme, status: "draft" }, true);
      setSessionNote("Saved in this session only. It is not stored on the server.");
      return;
    }
    if (catalogue.theme(theme.themeId)?.lifecycle === "Archived") {
      setSessionNote("This theme is archived. Reactivate it before editing. The published version was not changed.");
      return;
    }
    try {
      await catalogue.saveDraft(theme);
      setDirty(false);
      setInspectedVersion(null);
      setSessionNote("Draft saved in the theme catalogue.");
    } catch (error) {
      setSessionNote(error instanceof Error ? error.message : "The draft was not saved.");
    }
  }

  async function addTheme() {
    if (!catalogue?.online) {
      createTheme(themes, setThemes, setActiveId);
      setDirty(false);
      return;
    }
    const created = { ...editorTheme(), themeId: `eaos-admin-new-${themes.length + 1}`, themeName: "New admin theme", status: "draft" as const, themeVersion: 1 };
    try {
      const id = await catalogue.createTheme(created);
      setActiveId(id);
      setDirty(false);
      setInspectedVersion(null);
    } catch (error) {
      setSessionNote(error instanceof Error ? error.message : "The theme was not created.");
    }
  }

  async function copyTheme() {
    if (!theme) return;
    if (!catalogue?.online) {
      cloneActive(theme, themes, setThemes, setActiveId);
      setDirty(false);
      return;
    }
    try {
      const id = await catalogue.cloneTheme(theme.themeId);
      setActiveId(id);
      setDirty(false);
      setInspectedVersion(null);
    } catch (error) {
      setSessionNote(error instanceof Error ? error.message : "The theme was not cloned.");
    }
  }

  async function deleteTheme() {
    if (!theme || !catalogue?.online) {
      removeActive(theme, themes, runtimeThemeId, operationRef, setThemes, setActiveId, dirty, setSessionNote);
      return;
    }
    if (!window.confirm(`Delete ${theme.themeName}? This removes the draft from the theme catalogue.`)) return;
    try {
      await catalogue.deleteDraft(theme.themeId);
      setDirty(false);
      setInspectedVersion(null);
    } catch (error) {
      setSessionNote(error instanceof Error ? error.message : "The draft was not deleted.");
    }
  }

  if (!theme || !appearance || !validation) return null;
  const runtimeThemeId = runtime?.themeDefinitionId ?? SESSION_FALLBACK_THEME_ID;
  const deletion = deletionDecision(theme, themes, runtimeThemeId, operationRef.current);
  const publishedOnServer = Boolean(serverTheme?.versions.some((version) => version.status === "Published" || version.status === "Archived"));
  const assignedOnServer = catalogue?.assignmentThemeKey === theme.themeId;
  const serverDeleteAllowed = Boolean(catalogue?.online && serverTheme && !publishedOnServer && !assignedOnServer);
  const deleteAllowed = catalogue?.online ? serverDeleteAllowed : deletion.allowed;
  const deleteReason = catalogue?.online
    ? (serverDeleteAllowed ? "Delete this draft from the theme catalogue." : "A published, archived, or selected theme cannot be deleted.")
    : deletion.reason;
  const archived = serverTheme?.lifecycle === "Archived";
  const locked = Boolean(archived || (inspected && !inspected.editable));
  const publishEnabled = Boolean(catalogue?.online && !archived && serverVersion?.editable && serverVersion.status === "Validated" && !(inspected && !inspected.editable));
  const archiveEnabled = Boolean(catalogue?.online && serverTheme?.lifecycle === "Published");
  const reactivateEnabled = Boolean(catalogue?.online && archived);

  return (
    <div className="theme-designer-page">
      <header className="page-heading theme-designer-heading">
        <div>
          <h1>Theme Designer</h1>
          <p>Customize your Admin application's visual identity.</p>
        </div>
        <Button variant="success" type="button" onClick={saveDraft}>Save theme</Button>
      </header>
      <div className="theme-action-bar" aria-label="Theme management">
        <select id="theme-list" className="editor-control" aria-label="Select theme" value={theme.themeId} onChange={(event) => setActiveId(event.target.value)}>
          {themes.map((item) => <option key={item.themeId} value={item.themeId}>{item.themeName}</option>)}
        </select>
        <input id="theme-name" className="editor-control" aria-label="Theme name" value={theme.themeName} onChange={(event) => update({ ...theme, themeName: event.target.value })} />
        <span className="theme-status">{theme.status}</span>
        <span className="editor-note">Id {theme.themeId}</span>
        <Button type="button" variant="secondary" onClick={() => { void addTheme(); }}>New Theme</Button>
        <Button variant="success" type="button" onClick={() => { void saveDraft(); }}>Save draft</Button>
        <Button type="button" variant="secondary" onClick={() => { void copyTheme(); }}>Clone</Button>
        <Button type="button" variant="outline" disabled={!deleteAllowed} title={deleteReason} onClick={() => { void deleteTheme(); }}>Delete</Button>
        {deleteAllowed ? null : <span className="editor-note" data-delete-block="true">{deleteReason}</span>}
        <Button type="button" variant="outline" onClick={() => resetActive(theme, update, dirty)}>Reset</Button>
        <Button type="button" variant="outline" onClick={() => setTransferOpen(true)}>Import</Button>
        <Button type="button" variant="outline" onClick={() => setTransferOpen(true)}>Export</Button>
        {serverTheme ? (
          <select className="editor-control" aria-label="Version history" value={inspected?.versionNumber ?? serverVersion?.versionNumber ?? ""} onChange={(event) => {
            const versionNumber = Number(event.target.value);
            const version = serverTheme.versions.find((item) => item.versionNumber === versionNumber);
            setInspectedVersion(version && !version.editable ? versionNumber : null);
            if (version) update(version.definition, true);
          }}>
            {serverTheme.versions.map((version) => <option key={version.versionNumber} value={version.versionNumber}>{`Version ${version.versionNumber} ${version.status}`}</option>)}
          </select>
        ) : null}
        <Button type="button" variant="outline" disabled={!catalogue?.online || !serverVersion?.editable} title={catalogue?.online ? "Validate the saved draft on the server." : "Validation uses the theme catalogue."} onClick={() => { if (serverTheme) void catalogue?.validateDraft(serverTheme.themeKey).catch((error: unknown) => setSessionNote(error instanceof Error ? error.message : "Validation failed.")); }}>Validate</Button>
        <Button type="button" variant="ghost" disabled={!publishEnabled} title={publishEnabled ? "Publish the validated draft. The published version is immutable." : "Publish is available after the catalogue validates this draft."} onClick={() => { if (serverTheme) void catalogue?.publishDraft(serverTheme.themeKey).then(() => setSessionNote("Published version is immutable.")).catch((error: unknown) => setSessionNote(error instanceof Error ? error.message : "Publish failed.")); }}>Publish</Button>
        <Button type="button" variant="ghost" disabled={!archiveEnabled} title={archiveEnabled ? "Archive this theme. Published history stays readable and is not deleted." : "Archive is available for a published theme."} onClick={() => { if (serverTheme) void catalogue?.archiveTheme(serverTheme.themeKey).then(() => setSessionNote("Theme archived. It cannot be newly selected. Published history remains readable.")).catch((error: unknown) => setSessionNote(error instanceof Error ? error.message : "Archive failed.")); }}>Archive</Button>
        <Button type="button" variant="ghost" disabled={!reactivateEnabled} title={reactivateEnabled ? "Restore selection eligibility. The published payload is not modified." : "Reactivate is available for an archived theme."} onClick={() => { if (serverTheme) void catalogue?.reactivateTheme(serverTheme.themeKey).then(() => setSessionNote("Theme reactivated. Select it again in Admin Settings. The published payload was not modified.")).catch((error: unknown) => setSessionNote(error instanceof Error ? error.message : "Reactivate failed.")); }}>Reactivate</Button>
      </div>
      {sessionNote ? <p className="editor-note theme-session-note">{sessionNote}</p> : null}
      {archived ? <p className="editor-note">This theme is archived. Reactivate it before editing. Published history stays unchanged.</p> : null}
      {locked && !archived ? <p className="editor-note">This published version is immutable. Save draft creates a new draft.</p> : null}
      {serverVersion?.validation?.issues?.length ? <p className="editor-note">{serverVersion.validation.issues.map((issue) => `${issue.severity}: ${issue.message}`).join(" ")}</p> : null}
      <div className="theme-workbench" data-workbench="36-64">
        <section className="theme-editor-panel admin-theme-editor" aria-label="Theme customization" data-editing={editing}>
          <div className="theme-editor-scroll">
            <fieldset className="theme-editor-body" disabled={locked}>
              <div className="palette-families" aria-label="Brand palette families">
                {PALETTE_IDS.map((id) => {
                  const palette = appearance.palettes[id];
                  const selected = paletteId === id;
                  return (
                    <button key={id} type="button" aria-label={familyLabel[id]} aria-pressed={selected} className={selected ? "palette-card selected" : "palette-card"} onClick={() => { setPaletteId(id); setCustomize("Brand Palettes"); setProposal(null); }}>
                      <span className="swatch" style={{ background: palette.shades["500"] }} />
                      <span>
                        <strong>{familyLabel[id]}</strong>
                        <small>{palette.shades["500"]}</small>
                        {id === "custom" && palette.displayName !== "Custom" && palette.displayName !== "Highlight" ? <small>{palette.displayName}</small> : null}
                      </span>
                    </button>
                  );
                })}
              </div>
              <label className="editor-label" htmlFor="customize">Customize</label>
              <select id="customize" className="editor-control" aria-label="Customize" value={customize} onChange={(event) => setCustomize(event.target.value as Customize)}>
                {customizeOptions.map((option) => <option key={option} value={option}>{option}</option>)}
              </select>
              <div className="editor-workspace">
                {customize === "Brand Palettes" && (
                  <Palettes
                    appearance={appearance}
                    paletteId={paletteId}
                    locks={locks}
                    setLocks={setLocks}
                    overwrite={overwrite}
                    setOverwrite={setOverwrite}
                    proposal={proposal}
                    setProposal={setProposal}
                    onShade={(shade, hex) => update(setPaletteShade(theme, editing, paletteId, shade, hex))}
                    onApply={(shades) => { update(setPaletteShades(theme, editing, paletteId, shades)); setProposal(null); }}
                  />
                )}
                {customize === "Status Colors" && <StatusColors appearance={appearance} onChange={(key, color) => update(setSemanticColor(theme, editing, key, color))} />}
                {customize === "Semantic Colors" && <SemanticEditor appearance={appearance} onChange={(key, color) => update(setSemanticColor(theme, editing, key, color))} />}
                {customize === "Navigation" && <NavigationEditor theme={theme} mode={editing} update={update} />}
                {customize === "Components" && <ComponentEditor theme={theme} mode={editing} update={update} />}
                {customize === "Typography" && (
                  <TypographyEditor
                    appearance={appearance}
                    roleId={roleId}
                    setRoleId={setRoleId}
                    onScale={(scale) => update(setTypographyScale(theme, editing, scale))}
                    onRole={(patch) => update(setRole(theme, editing, roleId, patch))}
                  />
                )}
                {customize === "Density and Geometry" && <DensityEditor appearance={appearance} onDensity={(density) => update(setDensity(theme, editing, density))} />}
                {customize === "Motion and Elevation" && (
                  <MotionEditor appearance={appearance} onElevation={(elevation) => update(setElevation(theme, editing, elevation))} onMotion={(motion) => update(setMotion(theme, editing, motion))} />
                )}
                {customize === "Validation and Accessibility" && <ValidationPanel theme={theme} validation={validation} />}
                {transferOpen ? (
                  <ImportExport
                    theme={theme}
                    persisted={Boolean(catalogue?.online)}
                    importText={importText}
                    setImportText={setImportText}
                    message={importMessage}
                    replaceConfirmed={replaceConfirmed}
                    setReplaceConfirmed={setReplaceConfirmed}
                    onImport={() => {
                      if (operationRef.current) {
                        setImportMessage(deletionDecision(theme, themes, runtimeThemeId, operationRef.current).reason);
                        return;
                      }
                      operationRef.current = "import";
                      try {
                        const imported = importTheme(importText, replaceConfirmed, themes, setThemes, setActiveId, setImportMessage);
                        if (imported && catalogue?.online) {
                          const save = catalogue.theme(imported.themeId) ? catalogue.saveDraft(imported) : catalogue.createTheme(imported);
                          void save.catch((error: unknown) => setImportMessage(error instanceof Error ? error.message : "The catalogue rejected the import."));
                        }
                      } finally {
                        operationRef.current = null;
                      }
                    }}
                  />
                ) : null}
              </div>
            </fieldset>
          </div>
        </section>
        <Preview theme={theme} editing={editing} />
      </div>
    </div>
  );
}

function Palettes(props: {
  appearance: ThemeAppearanceProfile;
  paletteId: PaletteId;
  locks: ReadonlySet<string>;
  setLocks: (locks: ReadonlySet<string>) => void;
  overwrite: boolean;
  setOverwrite: (value: boolean) => void;
  proposal: Record<ShadeKey, string> | null;
  setProposal: (value: Record<ShadeKey, string> | null) => void;
  onShade: (shade: ShadeKey, hex: string) => void;
  onApply: (shades: Record<ShadeKey, string>) => void;
}) {
  const palette = props.appearance.palettes[props.paletteId];
  const base = palette.shades["500"];
  const onWhite = contrastRatio(base, props.appearance.white);
  const onBlack = contrastRatio(base, props.appearance.black);
  function propose(from: string) {
    const family = generateShadeFamily(from);
    if (!family) {
      props.setProposal(null);
      return;
    }
    const locked = new Set(SHADE_KEYS.filter((shade) => props.locks.has(`${props.paletteId}:${shade}`)));
    props.setProposal(applyShadeFamily(palette.shades, family, locked, props.overwrite));
  }
  return (
    <div>
      <h3>{familyLabel[props.paletteId]} shades</h3>
      <div className="shade-strip">
        {SHADE_KEYS.map((shade) => (
          <ShadeRow
            key={shade}
            shade={shade}
            value={palette.shades[shade]}
            locked={props.locks.has(`${props.paletteId}:${shade}`)}
            onLock={(locked) => props.setLocks(toggleLock(props.locks, `${props.paletteId}:${shade}`, locked))}
            onChange={(hex) => {
              props.onShade(shade, hex);
              if (shade === "500") propose(hex);
            }}
          />
        ))}
      </div>
      <label className="editor-label"><input type="checkbox" checked={props.overwrite} onChange={(event) => props.setOverwrite(event.target.checked)} /> Overwrite kept shades</label>
      <Button type="button" onClick={() => propose(palette.shades["500"])}>Re-generate Brand Colors</Button>
      {props.proposal ? (
        <div className="palette-proposal">
          <p className="editor-note">Proposed {familyLabel[props.paletteId]} family. Other families stay unchanged until you apply this one.</p>
          <div className="shade-strip proposal-strip">
            {SHADE_KEYS.map((shade) => <span key={shade}><i style={{ background: props.proposal?.[shade] }} />{shade} {props.proposal?.[shade]}</span>)}
          </div>
          <Button type="button" onClick={() => props.proposal && props.onApply(props.proposal)}>Apply generated shades</Button>
        </div>
      ) : null}
      <div className="palette-contrast">
        <span style={{ background: props.appearance.white, color: base }}>500 on white {onWhite ? onWhite.ratio : "unresolved"}</span>
        <span style={{ background: props.appearance.black, color: base }}>500 on black {onBlack ? onBlack.ratio : "unresolved"}</span>
        <p className="editor-note">These samples are not a WCAG conformance claim. Semantic pairs are checked in Validation and Accessibility.</p>
      </div>
    </div>
  );
}

function StatusColors({ appearance, onChange }: { appearance: ThemeAppearanceProfile; onChange: (key: keyof ThemeAppearanceProfile["semantic"], color: ThemeColor) => void }) {
  return (
    <div className="status-colors">
      <h3>Status colors</h3>
      <p className="editor-hint">Each foreground is the better of white and black for that background. The ratio is that pair. It is not a WCAG conformance claim.</p>
      {statusFields.map((field) => (
        <StatusRow key={field.name} name={field.name} appearance={appearance} background={appearance.semantic[field.background]} foreground={appearance.semantic[field.foreground]} border={appearance.semantic[field.border]} onBackground={(color) => onChange(field.background, color)} onForeground={(color) => onChange(field.foreground, color)} onBorder={(color) => onChange(field.border, color)} />
      ))}
    </div>
  );
}

function StatusRow(props: {
  name: string;
  appearance: ThemeAppearanceProfile;
  background: ThemeColor;
  foreground: ThemeColor;
  border: ThemeColor;
  onBackground: (color: ThemeColor) => void;
  onForeground: (color: ThemeColor) => void;
  onBorder: (color: ThemeColor) => void;
}) {
  const background = resolveThemeColor(props.appearance, props.background);
  const foreground = resolveThemeColor(props.appearance, props.foreground);
  const border = resolveThemeColor(props.appearance, props.border);
  const pair = background && foreground ? contrastRatio(foreground, background) : null;
  return (
    <div className="status-row">
      <span className="status-preview" data-contrast={pair ? String(pair.ratio) : ""} style={{ background: background ?? "transparent", color: foreground ?? "inherit", borderColor: border ?? "transparent" }}>{props.name}</span>
      {pair ? <small className="editor-note">{foreground} on {background}, {pair.ratio}:1</small> : null}
      <StatusHex label={`${props.name} background`} value={background} onChange={props.onBackground} />
      <StatusHex label={`${props.name} foreground`} value={foreground} onChange={props.onForeground} />
      <StatusHex label={`${props.name} border`} value={border} onChange={props.onBorder} />
    </div>
  );
}

function StatusHex({ label, value, onChange }: { label: string; value: string | null; onChange: (color: ThemeColor) => void }) {
  const [draft, setDraft] = useState(value ?? "");
  useEffect(() => { setDraft(value ?? ""); }, [value]);
  const valid = parseHex(draft);
  return (
    <label className="status-hex">
      <span>{label}</span>
      <input aria-label={`${label} color`} type="color" value={valid ? draft : "#000000"} onChange={(event) => { const next = event.target.value.toLowerCase(); setDraft(next); onChange({ source: "hex", value: next }); }} />
      <input className="editor-control" aria-label={`${label} hex`} value={draft} onChange={(event) => { const next = event.target.value.toLowerCase(); setDraft(next); if (parseHex(next)) onChange({ source: "hex", value: next }); }} />
      {valid ? null : <small className="editor-hint">Enter a 6-digit hex color.</small>}
    </label>
  );
}

function ShadeRow({ shade, value, locked, onLock, onChange }: { shade: ShadeKey; value: string; locked: boolean; onLock: (locked: boolean) => void; onChange: (hex: string) => void }) {
  const [draft, setDraft] = useState(value);
  useEffect(() => { setDraft(value); }, [value]);
  const rgb = parseHex(draft);
  function commit(next: string) {
    const normalized = next.toLowerCase();
    setDraft(normalized);
    if (parseHex(normalized)) onChange(normalized);
  }
  return (
    <div className="shade-cell">
      <span className="swatch" style={{ background: rgb ? draft : "transparent" }} />
      <span className="editor-label">{shade}</span>
      <input aria-label={`${shade} color`} type="color" value={rgb ? draft : "#000000"} onChange={(event) => commit(event.target.value)} />
      <input className="editor-control" aria-label={`${shade} hex`} value={draft} onChange={(event) => commit(event.target.value)} />
      <label><input type="checkbox" checked={locked} aria-label={`Keep shade ${shade}`} onChange={(event) => onLock(event.target.checked)} /> Lock</label>
      {rgb ? null : <p className="editor-hint">Use #RRGGBB.</p>}
    </div>
  );
}

function SemanticEditor({ appearance, onChange }: { appearance: ThemeAppearanceProfile; onChange: (key: keyof ThemeAppearanceProfile["semantic"], color: ThemeColor) => void }) {
  return (
    <div>
      {semanticGroups.map((group) => (
        <details key={group.title} open={group.title === "Base colors"}>
          <summary>{group.title}</summary>
          <p className="editor-hint">{group.hint}</p>
          {group.keys.map((key) => (
            <ColorSetting key={key} label={key} hint={semanticHint[key] ?? "Semantic color for this role."} appearance={appearance} value={appearance.semantic[key]} onChange={(color) => onChange(key, color)} />
          ))}
        </details>
      ))}
    </div>
  );
}

function NavigationEditor({ theme, mode, update }: { theme: ThemeDraft; mode: EditableAppearance; update: (theme: ThemeDraft) => void }) {
  const navigation = theme.appearances[mode].navigation;
  const paint = (assign: AppearanceMutator) => update(editAppearance(theme, mode, assign));
  return (
    <div>
      <details open>
        <summary>Top bar</summary>
        <ColorSetting label="Top bar background" hint="Background of the admin top bar." appearance={theme.appearances[mode]} value={navigation.topBar.background} onChange={(color) => paint((appearance) => { appearance.navigation.topBar.background = color; })} />
        <ColorSetting label="Top bar foreground" hint="Text and icons on the top bar." appearance={theme.appearances[mode]} value={navigation.topBar.foreground} onChange={(color) => paint((appearance) => { appearance.navigation.topBar.foreground = color; })} />
        <ColorSetting label="Top bar border" hint="Line under the top bar." appearance={theme.appearances[mode]} value={navigation.topBar.border} onChange={(color) => paint((appearance) => { appearance.navigation.topBar.border = color; })} />
      </details>
      <details>
        <summary>Sidebar</summary>
        <ColorSetting label="Sidebar background" hint="Background color of the Admin navigation sidebar." appearance={theme.appearances[mode]} value={navigation.sidebar.background} onChange={(color) => paint((appearance) => { appearance.navigation.sidebar.background = color; })} />
        <ColorSetting label="Sidebar foreground" hint="Menu text on the sidebar." appearance={theme.appearances[mode]} value={navigation.sidebar.foreground} onChange={(color) => paint((appearance) => { appearance.navigation.sidebar.foreground = color; })} />
        <ColorSetting label="Sidebar muted text" hint="Secondary sidebar text." appearance={theme.appearances[mode]} value={navigation.sidebar.mutedText} onChange={(color) => paint((appearance) => { appearance.navigation.sidebar.mutedText = color; })} />
        <ColorSetting label="Selected menu background" hint="Background of the selected menu item." appearance={theme.appearances[mode]} value={navigation.sidebar.selectedBackground} onChange={(color) => paint((appearance) => { appearance.navigation.sidebar.selectedBackground = color; })} />
        <ColorSetting label="Selected menu foreground" hint="Text of the selected menu item." appearance={theme.appearances[mode]} value={navigation.sidebar.selectedForeground} onChange={(color) => paint((appearance) => { appearance.navigation.sidebar.selectedForeground = color; })} />
        <label className="editor-label" htmlFor="border-position">Selected menu border</label>
        <p className="editor-hint">Which edge of the selected item shows a border.</p>
        <select id="border-position" className="editor-control" aria-label="Selected menu border" value={navigation.sidebar.selectedBorderPosition} onChange={(event) => paint((appearance) => { appearance.navigation.sidebar.selectedBorderPosition = event.target.value as typeof navigation.sidebar.selectedBorderPosition; })}>
          {["none", "all", "left", "top", "right", "bottom"].map((position) => <option key={position} value={position}>{position}</option>)}
        </select>
        <label className="editor-label" htmlFor="border-thickness">Selected border thickness</label>
        <input id="border-thickness" className="editor-control" value={navigation.sidebar.selectedBorderThickness} onChange={(event) => paint((appearance) => { appearance.navigation.sidebar.selectedBorderThickness = event.target.value; })} />
        <label className="editor-label" htmlFor="border-radius">Selected border radius</label>
        <input id="border-radius" className="editor-control" value={navigation.sidebar.selectedBorderRadius} onChange={(event) => paint((appearance) => { appearance.navigation.sidebar.selectedBorderRadius = event.target.value; })} />
      </details>
      <details>
        <summary>Info panel</summary>
        <ColorSetting label="Info panel background" hint="Background of the right information panel." appearance={theme.appearances[mode]} value={navigation.rightPanel.background} onChange={(color) => paint((appearance) => { appearance.navigation.rightPanel.background = color; })} />
        <ColorSetting label="Info panel foreground" hint="Text in the right information panel." appearance={theme.appearances[mode]} value={navigation.rightPanel.foreground} onChange={(color) => paint((appearance) => { appearance.navigation.rightPanel.foreground = color; })} />
        <ColorSetting label="Info panel border" hint="Edge between the panel and the page." appearance={theme.appearances[mode]} value={navigation.rightPanel.border} onChange={(color) => paint((appearance) => { appearance.navigation.rightPanel.border = color; })} />
        <ColorSetting label="Selected tab background" hint="Background of the selected info-panel tab." appearance={theme.appearances[mode]} value={navigation.rightPanelSelectedTab.background} onChange={(color) => paint((appearance) => { appearance.navigation.rightPanelSelectedTab.background = color; })} />
        <ColorSetting label="Selected tab foreground" hint="Text of the selected info-panel tab." appearance={theme.appearances[mode]} value={navigation.rightPanelSelectedTab.foreground} onChange={(color) => paint((appearance) => { appearance.navigation.rightPanelSelectedTab.foreground = color; })} />
      </details>
      <details>
        <summary>Footer</summary>
        <ColorSetting label="Footer background" hint="Background of the admin footer." appearance={theme.appearances[mode]} value={navigation.footer.background} onChange={(color) => paint((appearance) => { appearance.navigation.footer.background = color; })} />
        <ColorSetting label="Footer foreground" hint="Status text in the footer." appearance={theme.appearances[mode]} value={navigation.footer.foreground} onChange={(color) => paint((appearance) => { appearance.navigation.footer.foreground = color; })} />
        <ColorSetting label="Footer border" hint="Line above the footer." appearance={theme.appearances[mode]} value={navigation.footer.border} onChange={(color) => paint((appearance) => { appearance.navigation.footer.border = color; })} />
      </details>
    </div>
  );
}

function ComponentEditor({ theme, mode, update }: { theme: ThemeDraft; mode: EditableAppearance; update: (theme: ThemeDraft) => void }) {
  const components = theme.appearances[mode].components;
  const paint = (assign: AppearanceMutator) => update(editAppearance(theme, mode, assign));
  return (
    <div>
      <ColorSetting label="Card background" hint="Surface behind a card." appearance={theme.appearances[mode]} value={components.cardBackground} onChange={(color) => paint((appearance) => { appearance.components.cardBackground = color; })} />
      <ColorSetting label="Card foreground" hint="Text on a card." appearance={theme.appearances[mode]} value={components.cardForeground} onChange={(color) => paint((appearance) => { appearance.components.cardForeground = color; })} />
      <ColorSetting label="Dialog title background" hint="Title bar of a dialog." appearance={theme.appearances[mode]} value={components.dialogTitleBackground} onChange={(color) => paint((appearance) => { appearance.components.dialogTitleBackground = color; })} />
      <ColorSetting label="Dialog title foreground" hint="Title text on a dialog." appearance={theme.appearances[mode]} value={components.dialogTitleForeground} onChange={(color) => paint((appearance) => { appearance.components.dialogTitleForeground = color; })} />
      <ColorSetting label="Border" hint="Default control and card border." appearance={theme.appearances[mode]} value={components.border} onChange={(color) => paint((appearance) => { appearance.components.border = color; })} />
      <ColorSetting label="Ring" hint="Focus ring color." appearance={theme.appearances[mode]} value={components.ring} onChange={(color) => paint((appearance) => { appearance.components.ring = color; })} />
      <label className="editor-label" htmlFor="control-radius">Control radius</label>
      <p className="editor-hint">Corner radius used by form controls. The approved lengths stay locked.</p>
      <select id="control-radius" className="editor-control" value={components.controlRadius} onChange={(event) => paint((appearance) => { appearance.components.controlRadius = event.target.value; })}>
        {Object.entries(components.radiusScale).map(([name, length]) => <option key={name} value={length}>{name} {length}</option>)}
      </select>
      <p className="editor-note">Current value {components.controlRadius}. Locked.</p>
    </div>
  );
}

function TypographyEditor(props: {
  appearance: ThemeAppearanceProfile;
  roleId: TypographyRoleId;
  setRoleId: (id: TypographyRoleId) => void;
  onScale: (scale: number) => void;
  onRole: (patch: Partial<ThemeAppearanceProfile["roles"][TypographyRoleId]>) => void;
}) {
  const role = props.appearance.roles[props.roleId];
  return (
    <div>
      <label className="editor-label" htmlFor="type-scale">Typography scale {props.appearance.typographyScale.toFixed(1)}</label>
      <p className="editor-hint">Scales typography only. It does not change shell dimensions or control geometry. Range 0.6 to 3.0, step 0.1.</p>
      <input id="type-scale" className="editor-control" type="range" min={0.6} max={3} step={0.1} value={props.appearance.typographyScale} onChange={(event) => props.onScale(Number(event.target.value))} />
      <label className="editor-label" htmlFor="role-id">Typography role</label>
      <select id="role-id" className="editor-control" value={props.roleId} onChange={(event) => props.setRoleId(event.target.value as TypographyRoleId)}>
        {roleGroups.map((group) => (
          <optgroup key={group.name} label={group.name}>
            {group.ids.map((id) => <option key={id} value={id}>{id}</option>)}
          </optgroup>
        ))}
      </select>
      <p className="editor-hint">{roleUsage(props.roleId)}{role.inheritsFrom ? ` This role also records an inheritance link to ${role.inheritsFrom}.` : ""}</p>
      <label className="editor-label" htmlFor="role-family">Font family</label>
      <input id="role-family" className="editor-control" value={role.fontFamily} onChange={(event) => props.onRole({ fontFamily: event.target.value })} />
      <label className="editor-label" htmlFor="role-size">Font size</label>
      <select id="role-size" className="editor-control" value={role.size} onChange={(event) => props.onRole({ size: event.target.value as typeof role.size })}>
        {ROLE_SIZE_KEYS.map((size) => <option key={size} value={size}>{size}</option>)}
      </select>
      <label className="editor-label" htmlFor="role-weight">Font weight</label>
      <input id="role-weight" className="editor-control" type="number" value={String(role.fontWeight)} onChange={(event) => props.onRole({ fontWeight: Number(event.target.value) })} />
      <label className="editor-label" htmlFor="role-line">Line height</label>
      <input id="role-line" className="editor-control" value={String(role.lineHeight)} onChange={(event) => props.onRole({ lineHeight: Number(event.target.value) })} />
      <label className="editor-label" htmlFor="role-spacing">Letter spacing</label>
      <input id="role-spacing" className="editor-control" value={role.letterSpacing} onChange={(event) => props.onRole({ letterSpacing: event.target.value })} />
      <label className="editor-label" htmlFor="role-transform">Text transform</label>
      <select id="role-transform" className="editor-control" value={role.textTransform} onChange={(event) => props.onRole({ textTransform: event.target.value as typeof role.textTransform })}>
        {["none", "uppercase", "lowercase", "capitalize"].map((item) => <option key={item} value={item}>{item}</option>)}
      </select>
      <label className="editor-label"><input type="checkbox" checked={role.italic} onChange={(event) => props.onRole({ italic: event.target.checked })} /> Italic</label>
      <p className="editor-sample" style={{ fontFamily: role.fontFamily, fontSize: effectiveFontSize(role.size, props.appearance.typographyScale), fontWeight: role.fontWeight, lineHeight: role.lineHeight, letterSpacing: role.letterSpacing, textTransform: role.textTransform, fontStyle: role.italic ? "italic" : "normal" }}>Sample of {props.roleId}</p>
    </div>
  );
}

function DensityEditor({ appearance, onDensity }: { appearance: ThemeAppearanceProfile; onDensity: (density: ThemeAppearanceProfile["components"]["density"]) => void }) {
  const padding = appearance.components.density === "compact" ? 8 : appearance.components.density === "spacious" ? 24 : 16;
  return (
    <div>
      <label className="editor-label" htmlFor="density">Density</label>
      <p className="editor-hint">Preview content padding. Top bar stays {appearance.layout.topBarHeight}. Sidebar stays {appearance.layout.sidebarWidth}.</p>
      <select id="density" className="editor-control" value={appearance.components.density} onChange={(event) => onDensity(event.target.value as ThemeAppearanceProfile["components"]["density"])}>
        <option value="compact">Compact</option>
        <option value="comfortable">Comfortable</option>
        <option value="spacious">Spacious</option>
      </select>
      <p className="editor-note">Current padding {padding}px.</p>
    </div>
  );
}

function MotionEditor(props: {
  appearance: ThemeAppearanceProfile;
  onElevation: (elevation: ThemeAppearanceProfile["components"]["elevation"]) => void;
  onMotion: (motion: ThemeAppearanceProfile["layout"]["motion"]) => void;
}) {
  return (
    <div>
      <label className="editor-label" htmlFor="elevation">Elevation</label>
      <p className="editor-hint">Shadow level stored on the profile and shown on the preview card.</p>
      <select id="elevation" className="editor-control" value={props.appearance.components.elevation} onChange={(event) => props.onElevation(event.target.value as ThemeAppearanceProfile["components"]["elevation"])}>
        {["flat", "soft", "raised", "floating"].map((item) => <option key={item} value={item}>{item}</option>)}
      </select>
      <label className="editor-label" htmlFor="motion">Motion</label>
      <p className="editor-hint">Sidebar, panel, and dropdown durations. Reduced sets those durations to 0.</p>
      <select id="motion" className="editor-control" value={props.appearance.layout.motion} onChange={(event) => props.onMotion(event.target.value as ThemeAppearanceProfile["layout"]["motion"])}>
        {["reduced", "snappy", "smooth", "dramatic"].map((item) => <option key={item} value={item}>{item}</option>)}
      </select>
      <p className="editor-note">Sidebar {props.appearance.layout.sidebarDurationMs}ms. Panel {props.appearance.layout.rightPanelDurationMs}ms. Dropdown {props.appearance.layout.dropdownDurationMs}ms.</p>
    </div>
  );
}

function ValidationPanel({ theme, validation }: { theme: ThemeDraft; validation: ReturnType<typeof validateDefaultThemeDefinition> }) {
  const blocking = validation.issues.filter((issue) => issue.code !== "ACTIVE_STEP_UNRESOLVED" && issue.code !== "TYPOGRAPHY_SCALE_NOT_ON_STEP");
  const warnings = validation.issues.filter((issue) => !blocking.includes(issue));
  return (
    <div>
      <p className="editor-note">{validation.ok ? "No blocking errors." : "Blocking errors must be fixed before a future publish."}</p>
      <ul className="editor-issue">{blocking.map((issue) => <li key={`${issue.path}:${issue.code}`}>{issue.code}: {issue.message}</li>)}</ul>
      <ul className="editor-warning">{warnings.map((issue) => <li key={`${issue.path}:${issue.code}`}>Warning {issue.code}: {issue.message}</li>)}</ul>
      <p>Contrast calculator for this profile. This is not a WCAG conformance claim.</p>
      <DataTable
        label="Contrast calculator"
        enableGlobalFilter={false}
        showPagination={false}
        data={(["light", "dark"] as const).flatMap((profile) => contrastPairs.map((pair) => {
          const appearance = theme.appearances[profile];
          const [foreground, background] = pair.read(appearance);
          const result = contrastRatio(foreground ?? "", background ?? "");
          return {
            id: `${profile}:${pair.name}`,
            profile,
            pair: pair.name,
            foreground: foreground ?? "Unresolved",
            background: background ?? "Unresolved",
            ratio: result ? result.ratio : "Unresolved",
            normalText: result?.normalText ?? "Unresolved",
            largeText: result?.largeText ?? "Unresolved",
            suggestion: result?.recommendation ?? "Resolve both colors before judging contrast. Hover, disabled, and alpha overlay states are not in this table."
          };
        }))}
        getRowId={(row) => row.id}
        columns={[
          { id: "profile", header: "Profile", accessor: (row) => row.profile },
          { id: "pair", header: "Pair", accessor: (row) => row.pair },
          { id: "foreground", header: "Foreground", accessor: (row) => row.foreground },
          { id: "background", header: "Background", accessor: (row) => row.background },
          { id: "ratio", header: "Ratio", accessor: (row) => row.ratio },
          { id: "normal", header: "Normal text 4.5:1", accessor: (row) => row.normalText },
          { id: "large", header: "Large text 3:1", accessor: (row) => row.largeText },
          { id: "suggestion", header: "Suggestion", accessor: (row) => row.suggestion }
        ]}
      />
    </div>
  );
}

function Preview({ theme, editing }: { theme: ThemeDraft; editing: EditableAppearance }) {
  const appearance = theme.appearances[editing];
  const paint = (token: ThemeColor, fallback: string) => resolveThemeColor(appearance, token) ?? fallback;
  const background = resolvedSemantic(appearance, "background") ?? "#f5f7fb";
  const foreground = resolvedSemantic(appearance, "foreground") ?? "#111827";
  const sidebar = paint(appearance.navigation.sidebar.background, background);
  const padding = appearance.components.density === "compact" ? 8 : appearance.components.density === "spacious" ? 24 : 16;
  const selectedBorder = appearance.navigation.sidebar.selectedBorderPosition === "none" ? "0" : appearance.navigation.sidebar.selectedBorderThickness;
  const shadow = appearance.components.elevation === "flat" ? "none" : appearance.components.elevation === "floating" ? "0 16px 40px rgb(0 0 0 / 0.28)" : "0 8px 20px rgb(0 0 0 / 0.16)";
  const titleSize = effectiveFontSize(appearance.roles["page-header-text"].size, appearance.typographyScale);
  return (
    <aside className="theme-preview-panel admin-theme-preview" aria-label="Theme preview" data-preview-appearance={editing} data-preview-background={background} data-preview-foreground={foreground} data-preview-sidebar={sidebar} style={{ background, color: foreground }}>
      <p className="preview-copy">Draft {editing} preview. This does not change the running Admin Shell.</p>
      <div style={{ height: appearance.layout.topBarHeight, display: "flex", alignItems: "center", padding: "0 12px", background: paint(appearance.navigation.topBar.background, background), color: paint(appearance.navigation.topBar.foreground, foreground), borderBottom: `1px solid ${paint(appearance.navigation.topBar.border, "transparent")}` }}>DruChi Admin</div>
      <div style={{ display: "grid", gridTemplateColumns: "minmax(120px, 180px) minmax(0, 1fr) minmax(120px, 180px)", minHeight: 420 }}>
        <div style={{ background: sidebar, color: paint(appearance.navigation.sidebar.foreground, foreground), padding }}>
          <div style={{ opacity: 0.7, marginBottom: 8 }}>Workspace</div>
          <div style={{ marginBottom: 8 }}>Home</div>
          <div style={{ borderStyle: "solid", borderWidth: selectedBorder, borderColor: paint(appearance.navigation.sidebar.selectedBorderColor, "transparent"), background: paint(appearance.navigation.sidebar.selectedBackground, background), color: paint(appearance.navigation.sidebar.selectedForeground, foreground), borderRadius: appearance.navigation.sidebar.selectedBorderRadius, padding: 6 }}>Selected</div>
        </div>
        <ThemeProvider context="admin" appearance={appearance}>
          <div style={{ padding, color: foreground }}>
            <h2 style={{ margin: "0 0 4px", fontSize: titleSize, fontFamily: appearance.roles["page-header-text"].fontFamily }}>Orders</h2>
            <p style={{ marginTop: 0, color: resolvedSemantic(appearance, "mutedForeground") ?? foreground }}>Draft page description</p>
            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: 8 }}>
              <p style={{ margin: 0, padding: 8, background: paint(appearance.components.cardBackground, background), color: paint(appearance.components.cardForeground, foreground), border: `1px solid ${paint(appearance.components.border, "transparent")}`, borderRadius: appearance.components.controlRadius, boxShadow: shadow }}>Open orders</p>
              <p style={{ margin: 0, padding: 8, background: paint(appearance.components.cardBackground, background), color: paint(appearance.components.cardForeground, foreground), border: `1px solid ${paint(appearance.components.border, "transparent")}`, borderRadius: appearance.components.controlRadius }}>Card title</p>
            </div>
            <div className="hex-row" style={{ marginTop: 8 }}>
              <Button style={{ backgroundColor: resolvedSemantic(appearance, "primary") ?? undefined, color: resolvedSemantic(appearance, "primaryForeground") ?? undefined, boxShadow: "none" }}>Preview save</Button>
              <Button variant="secondary" style={{ backgroundColor: resolvedSemantic(appearance, "secondary") ?? undefined, color: resolvedSemantic(appearance, "secondaryForeground") ?? undefined, boxShadow: "none" }}>Secondary</Button>
            </div>
            <Input aria-label="Preview name" value="Draft" onValueChange={() => undefined} style={{ backgroundColor: paint(appearance.components.inputBackground, background), color: paint(appearance.components.inputForeground, foreground), borderColor: paint(appearance.components.inputBorder, foreground), maxWidth: "16rem", boxShadow: "none", marginTop: 8 }} />
            <table style={{ width: "100%", marginTop: 8, color: paint(appearance.components.tableHeaderForeground, foreground), background: paint(appearance.components.tableHeaderBackground, background) }}>
              <caption>Orders</caption>
              <tbody><tr style={{ background: paint(appearance.components.tableRowBackground, background), color: foreground }}><td>Row</td></tr></tbody>
            </table>
            <div className="hex-row">
              {(["success", "warning", "error", "info"] as const).map((name) => (
                <span key={name} data-status={name} style={{ padding: "2px 6px", background: resolvedSemantic(appearance, `${name}Background`) ?? background, color: resolvedSemantic(appearance, `${name}Foreground`) ?? foreground, border: `1px solid ${resolvedSemantic(appearance, `${name}Border`) ?? "transparent"}` }}>{name}</span>
              ))}
            </div>
          </div>
        </ThemeProvider>
        <div style={{ background: paint(appearance.navigation.rightPanel.background, background), color: paint(appearance.navigation.rightPanel.foreground, foreground), borderLeft: `1px solid ${paint(appearance.navigation.rightPanel.border, "transparent")}`, padding }}>
          <div>Details</div>
          <div style={{ display: "flex", gap: 4, marginTop: 8 }}>
            <span>Info</span>
            <span style={{ padding: "2px 4px", background: paint(appearance.navigation.rightPanelSelectedTab.background, background), color: paint(appearance.navigation.rightPanelSelectedTab.foreground, foreground) }}>Selected tab</span>
          </div>
        </div>
      </div>
      <div style={{ height: appearance.layout.footerHeight, display: "flex", alignItems: "center", padding: "0 12px", background: paint(appearance.navigation.footer.background, background), color: paint(appearance.navigation.footer.foreground, foreground), borderTop: `1px solid ${paint(appearance.navigation.footer.border, "transparent")}` }}>Footer status</div>
    </aside>
  );
}

function ImportExport(props: {
  theme: ThemeDraft;
  persisted: boolean;
  importText: string;
  setImportText: (value: string) => void;
  message: string;
  replaceConfirmed: boolean;
  setReplaceConfirmed: (value: boolean) => void;
  onImport: () => void;
}) {
  return (
    <div>
      <label className="editor-label" htmlFor="theme-export">Theme export</label>
      <p className="editor-hint">{props.persisted ? "JSON for the draft open in the designer. Save draft stores it in the theme catalogue." : "JSON for this definition. Copy it before leaving the page. This session copy is not stored on the server."}</p>
      <textarea id="theme-export" className="editor-control" readOnly value={JSON.stringify(props.theme)} />
      <label className="editor-label" htmlFor="theme-import">Theme import</label>
      <p className="editor-hint">Schema version 1 only. Replacing an existing id needs the confirmation below.</p>
      <textarea id="theme-import" className="editor-control" value={props.importText} onChange={(event) => props.setImportText(event.target.value)} />
      <label className="editor-label"><input type="checkbox" checked={props.replaceConfirmed} onChange={(event) => props.setReplaceConfirmed(event.target.checked)} /> Replace a theme with the same id</label>
      <Button type="button" onClick={props.onImport}>Import theme</Button>
      {props.message ? <p role="alert">{props.message}</p> : null}
    </div>
  );
}

function ColorSetting({ label, hint, appearance, value, onChange }: { label: string; hint: string; appearance: ThemeAppearanceProfile; value: ThemeColor; onChange: (color: ThemeColor) => void }) {
  const hex = resolveThemeColor(appearance, value);
  const [draft, setDraft] = useState(hex ?? "");
  useEffect(() => { setDraft(hex ?? ""); }, [hex]);
  const valid = parseHex(draft);
  return (
    <div className="color-setting">
      <span className="swatch" style={{ background: hex ?? "transparent" }} />
      <div>
        <label className="editor-label">{label}</label>
        <p className="editor-hint">{hint} Current {hex ?? "unresolved"}. {colorOrigin(value)}.</p>
        <div className="hex-row">
          <input aria-label={`${label} color`} type="color" value={valid ? draft : "#000000"} onChange={(event) => {
            const next = event.target.value.toLowerCase();
            setDraft(next);
            onChange({ source: "hex", value: next });
          }} />
          <input className="editor-control" aria-label={`${label} hex`} value={draft} onChange={(event) => {
            const next = event.target.value.toLowerCase();
            setDraft(next);
            if (parseHex(next)) onChange({ source: "hex", value: next });
          }} />
          <select className="editor-control" aria-label={label} value={colorValue(value)} onChange={(event) => onChange(colorFromValue(event.target.value))}>
            {value.source === "hex" ? <option value={colorValue(value)}>Explicit {value.value}</option> : null}
            {value.source === "ref" ? <option value={colorValue(value)}>Inherited {value.ref}</option> : null}
            {colorOptions()}
          </select>
        </div>
        {valid ? null : <p className="editor-hint">Enter a 6-digit hex color such as #112233.</p>}
      </div>
    </div>
  );
}

function colorOrigin(color: ThemeColor): string {
  if (color.source === "palette") return `Palette ${color.palette} ${color.shade}`;
  if (color.source === "utility") return `Utility ${color.utility}`;
  if (color.source === "hex") return "Explicit color";
  return `Inherited from ${color.ref}`;
}

function colorOptions() {
  return [
    <option key="white" value="utility|white">White</option>,
    <option key="black" value="utility|black">Black</option>,
    ...PALETTE_IDS.flatMap((palette) => SHADE_KEYS.map((shade) => <option key={`${palette}-${shade}`} value={`palette|${palette}|${shade}`}>{palette} {shade}</option>))
  ];
}

function colorValue(color: ThemeColor): string {
  if (color.source === "palette") return `palette|${color.palette}|${color.shade}`;
  if (color.source === "utility") return `utility|${color.utility}`;
  if (color.source === "hex") return `hex|${color.value}`;
  return `ref|${color.ref}`;
}

function colorFromValue(value: string): ThemeColor {
  const [source, first, second] = value.split("|");
  if (source === "utility" && (first === "white" || first === "black")) return { source: "utility", utility: first };
  if (source === "palette" && PALETTE_IDS.includes(first as PaletteId) && SHADE_KEYS.includes(second as ShadeKey)) {
    return { source: "palette", palette: first as PaletteId, shade: second as ShadeKey };
  }
  if (source === "hex" && parseHex(first ?? "")) return { source: "hex", value: (first ?? "").toLowerCase() };
  return { source: "ref", ref: first ?? "semantic.border" };
}

function roleUsage(id: TypographyRoleId): string {
  const known: Partial<Record<TypographyRoleId, string>> = {
    "application-name-text": "Application name in the top bar.",
    "page-header-text": "Page title.",
    "page-description-text": "Text under the page title.",
    "button-text": "Label inside a button. Size does not change the button height.",
    "primary-content-text": "Main reading text."
  };
  return known[id] ?? "Role stored on this appearance profile.";
}

function toggleLock(locks: ReadonlySet<string>, key: string, locked: boolean): ReadonlySet<string> {
  const next = new Set(locks);
  if (locked) next.add(key);
  else next.delete(key);
  return next;
}

function createTheme(themes: readonly ThemeDraft[], setThemes: (themes: ThemeDraft[]) => void, setActiveId: (id: string) => void) {
  const created = { ...editorTheme(), themeId: `eaos-admin-new-${themes.length + 1}`, themeName: "New admin theme", status: "draft" as const, themeVersion: 1 };
  setThemes([...themes, created]);
  setActiveId(created.themeId);
}

function resetActive(theme: ThemeDraft, update: (theme: ThemeDraft, clean?: boolean) => void, dirty: boolean) {
  if (dirty && !window.confirm("Reset this draft? Unsaved session changes will be replaced by the default profiles.")) return;
  update({ ...editorTheme(), themeId: theme.themeId, themeName: theme.themeName, status: "draft", themeVersion: theme.themeVersion, runtimeAppearance: theme.runtimeAppearance }, true);
}

function cloneActive(theme: ThemeDraft, themes: readonly ThemeDraft[], setThemes: (themes: ThemeDraft[]) => void, setActiveId: (id: string) => void) {
  const copy = { ...cloneTheme(theme), themeId: `eaos-admin-copy-${themes.length + 1}`, themeName: `${theme.themeName} copy`, status: "draft" as const, themeVersion: 1 };
  setThemes([...themes, copy]);
  setActiveId(copy.themeId);
}

function removeActive(
  theme: ThemeDraft,
  themes: readonly ThemeDraft[],
  runtimeThemeId: string,
  operationRef: { current: SessionOperation },
  setThemes: (themes: ThemeDraft[]) => void,
  setActiveId: (id: string) => void,
  dirty: boolean,
  setNotice: (notice: string) => void
) {
  if (operationRef.current) {
    setNotice(deletionDecision(theme, themes, runtimeThemeId, operationRef.current).reason);
    return;
  }
  const decision = deletionDecision(theme, themes, runtimeThemeId, null);
  if (!decision.allowed) {
    setNotice(decision.reason);
    return;
  }
  operationRef.current = "delete";
  const warning = dirty
    ? `Delete ${theme.themeName}? Unsaved session changes will be lost. This removes the session draft only.`
    : `Delete ${theme.themeName}? This removes the session draft only.`;
  const confirmed = window.confirm(warning);
  operationRef.current = null;
  if (!confirmed) return;
  const next = themes.filter((item) => item.themeId !== theme.themeId);
  const selected = themeAfterDeletion(next);
  if (!selected) return;
  setThemes(next);
  setActiveId(selected.themeId);
}

function importTheme(
  text: string,
  replaceConfirmed: boolean,
  themes: readonly ThemeDraft[],
  setThemes: (themes: ThemeDraft[]) => void,
  setActiveId: (id: string) => void,
  setMessage: (message: string) => void
): ThemeDraft | null {
  let parsed: unknown;
  try {
    parsed = JSON.parse(text);
  } catch {
    setMessage("Import rejected. The text is not JSON.");
    return null;
  }
  const candidate = parsed as ThemeDraft;
  if (!candidate || candidate.schemaVersion !== 1 || !candidate.appearances?.light || !candidate.appearances?.dark) {
    setMessage("Import rejected. Schema version 1 with Light and Dark appearances is required.");
    return null;
  }
  const validation = validateDefaultThemeDefinition(candidate as never);
  if (!validation.ok) {
    setMessage(`Import rejected. ${validation.issues.find((issue) => issue.code !== "ACTIVE_STEP_UNRESOLVED")?.message ?? "The definition is invalid."}`);
    return null;
  }
  const exists = themes.some((item) => item.themeId === candidate.themeId);
  if (exists && !replaceConfirmed) {
    setMessage("Import kept the existing theme. Confirm replacement to overwrite that id.");
    return null;
  }
  setThemes(exists ? themes.map((item) => (item.themeId === candidate.themeId ? candidate : item)) : [...themes, candidate]);
  setActiveId(candidate.themeId);
  setMessage(exists ? "Existing theme replaced." : "Theme imported.");
  return candidate;
}
