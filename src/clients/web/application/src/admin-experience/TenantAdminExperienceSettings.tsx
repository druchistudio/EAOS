import { useEffect, useState } from "react";
import { Button, Input, Select } from "@eaos/ui";
import {
  TYPOGRAPHY_SCALE_LIMITS,
  validateTypographyScale,
  type AdminAssetRef,
  type AdminThemeOverrides,
  type AdminTreatmentOverrides,
  type TenantAdminExperienceState,
  type TenantAvailableAsset,
  type TenantUpgradeInput,
  type TenantUpgradePreview
} from "@eaos/ui/admin-experience";
import type { TenantAdminExperience } from "./use-tenant-admin-experience";

const pinned = (assets: readonly TenantAvailableAsset[], key: string): AdminAssetRef | null => {
  const asset = assets.find((item) => item.assetKey === key);
  const version = asset?.versions[0];
  return asset && version ? { assetKey: asset.assetKey, versionId: version.versionId } : null;
};

/**
 * Tenant settings for the Admin Experience. A tenant may only choose what the application allows. The server enforces this
 * and the page only reflects it. A tenant can set one global typography scale and nothing else about type.
 */
export function TenantAdminExperienceSettings({ experience }: { experience: TenantAdminExperience }) {
  const state = experience.state;
  const effective = state?.effective;
  const [template, setTemplate] = useState("");
  const [theme, setTheme] = useState("");
  const [treatment, setTreatment] = useState("");
  const [scale, setScale] = useState("1");
  const [density, setDensity] = useState("");
  const [primary, setPrimary] = useState("");
  const [accent, setAccent] = useState("");
  const [mode, setMode] = useState("");
  const [slot, setSlot] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [preview, setPreview] = useState<{ readonly input: TenantUpgradeInput; readonly report: TenantUpgradePreview } | null>(null);

  useEffect(() => {
    if (!effective) return;
    setTemplate(effective.template.source === "platform-fallback" ? "" : effective.template.assetKey);
    setTheme(effective.theme.source === "platform-fallback" ? "" : effective.theme.assetKey);
    setTreatment(effective.treatment?.assetKey ?? "");
    setScale(String(effective.themeOverrides?.typographyScale ?? TYPOGRAPHY_SCALE_LIMITS.default));
    setDensity(effective.themeOverrides?.density ?? "");
    setPrimary(effective.themeOverrides?.colors?.primary ?? "");
    setAccent(effective.themeOverrides?.colors?.accent ?? "");
    setMode(effective.treatmentOverrides?.mode ?? "");
    setSlot(effective.treatmentOverrides?.activeSlot ?? "");
  }, [effective]);

  if (!state || !effective)
    return <section className="panel" aria-label="Admin experience"><h2>Admin experience</h2><p>{experience.message ?? "The platform default experience is in use."}</p></section>;

  const { capabilities, available } = state;

  async function save() {
    const parsedScale = Number(scale);
    const problem = capabilities.themeCustomization ? validateTypographyScale(parsedScale) : null;
    if (problem) {
      setError(problem.message);
      return;
    }
    setError(null);
    const themeOverrides: AdminThemeOverrides | null = capabilities.themeCustomization
      ? {
          ...(parsedScale !== TYPOGRAPHY_SCALE_LIMITS.default ? { typographyScale: parsedScale } : {}),
          ...(density ? { density: density as AdminThemeOverrides["density"] } : {}),
          ...(primary || accent ? { colors: { ...(primary ? { primary } : {}), ...(accent ? { accent } : {}) } } : {})
        }
      : null;
    const treatmentOverrides: AdminTreatmentOverrides | null = capabilities.treatmentCustomization
      ? { ...(mode ? { mode: mode as "light" | "dark" } : {}), ...(slot ? { activeSlot: slot as "a" | "b" } : {}) }
      : null;
    await experience.save({
      template: capabilities.templateSelection && template ? pinned(available.templates, template) : undefined,
      theme: capabilities.themeSelection && theme ? pinned(available.themes, theme) : undefined,
      treatment: capabilities.treatmentCustomization && treatment ? pinned(available.treatments, treatment) : undefined,
      themeOverrides: themeOverrides && Object.keys(themeOverrides).length > 0 ? themeOverrides : null,
      treatmentOverrides: treatmentOverrides && Object.keys(treatmentOverrides).length > 0 ? treatmentOverrides : null
    });
  }

  async function reviewUpgrade(upgrade: TenantAdminExperienceState["upgrades"][number]) {
    const input: TenantUpgradeInput = { assetType: upgrade.assetType as TenantUpgradeInput["assetType"], targetVersionId: upgrade.targetVersionId };
    const report = await experience.previewUpgrade(input);
    setPreview(report ? { input, report } : null);
  }

  const pick = (label: string, value: string, set: (value: string) => void, assets: readonly TenantAvailableAsset[], enabled: boolean) => (
    <label>{label}
      <Select value={value} onValueChange={set} disabled={!enabled || experience.busy}>
        <option value="">Application default</option>
        {assets.map((asset) => <option key={asset.assetKey} value={asset.assetKey}>{asset.name}</option>)}
      </Select>
    </label>
  );

  return (
    <section className="panel" aria-label="Admin experience">
      <h2>Admin experience</h2>
      {experience.stale ? <p role="status">Offline. These are your last saved settings.</p> : null}
      {experience.message && !experience.stale ? <p role="alert">{experience.message}</p> : null}
      {effective.diagnostics.map((item, index) => <p key={`${item.code}-${index}`} role="status">{item.message}</p>)}
      {!capabilities.templateSelection && !capabilities.themeSelection && !capabilities.themeCustomization && !capabilities.treatmentCustomization
        ? <p>Your administrator manages the look of this application.</p> : null}

      {pick("Layout template", template, setTemplate, available.templates, capabilities.templateSelection)}
      {pick("Theme", theme, setTheme, available.themes, capabilities.themeSelection)}
      {pick("Visual treatment", treatment, setTreatment, available.treatments, capabilities.treatmentCustomization)}

      {capabilities.themeCustomization ? (
        <>
          <label>Text size ({TYPOGRAPHY_SCALE_LIMITS.min} to {TYPOGRAPHY_SCALE_LIMITS.max}, 1 is standard)
            <Input aria-label="Text size" type="number" min={TYPOGRAPHY_SCALE_LIMITS.min} max={TYPOGRAPHY_SCALE_LIMITS.max} step={TYPOGRAPHY_SCALE_LIMITS.step} value={scale} onValueChange={setScale} />
          </label>
          <label>Density
            <Select value={density} onValueChange={setDensity}><option value="">Theme default</option><option value="compact">Compact</option><option value="comfortable">Comfortable</option><option value="spacious">Spacious</option></Select>
          </label>
          <label>Primary color<Input aria-label="Primary color" value={primary} onValueChange={setPrimary} placeholder="#2563eb" /></label>
          <label>Accent color<Input aria-label="Accent color" value={accent} onValueChange={setAccent} placeholder="#14b8a6" /></label>
        </>
      ) : null}
      {capabilities.treatmentCustomization ? (
        <>
          <label>Mode<Select value={mode} onValueChange={setMode}><option value="">Treatment default</option><option value="light">Light</option><option value="dark">Dark</option></Select></label>
          <label>Slot<Select value={slot} onValueChange={setSlot}><option value="">Treatment default</option><option value="a">A</option><option value="b">B</option></Select></label>
        </>
      ) : null}
      {error ? <p role="alert">{error}</p> : null}
      <div className="panel-actions">
        <Button type="button" onClick={() => void save()} loading={experience.busy}>Save</Button>
        <Button type="button" variant="outline" disabled={experience.busy} onClick={() => void experience.restoreDefaults()}>Restore application defaults</Button>
      </div>

      {state.upgrades.length > 0 ? (
        <div aria-label="Available upgrades">
          <h3>Newer versions are available</h3>
          <p>Your tenant stays on its current versions until you upgrade.</p>
          {state.upgrades.map((upgrade) => (
            <p key={`${upgrade.assetType}-${upgrade.assetKey}`}>
              {upgrade.assetKey}: {upgrade.currentVersion} to {upgrade.targetVersion}{" "}
              <Button type="button" size="sm" variant="outline" onClick={() => void reviewUpgrade(upgrade)}>Review</Button>
            </p>
          ))}
        </div>
      ) : null}
      {preview ? (
        <div role="status" aria-label="Upgrade preview">
          <p>{preview.report.assetKey} {preview.report.currentVersion} to {preview.report.targetVersion}: {preview.report.change}</p>
          {preview.report.conflicts.map((conflict) => <p key={conflict.path}>{conflict.message}</p>)}
          <Button type="button" disabled={experience.busy || !preview.report.canApplyWithoutLoss} onClick={() => void experience.applyUpgrade(preview.input).then((ok) => ok && setPreview(null))}>Upgrade</Button>
        </div>
      ) : null}
    </section>
  );
}
