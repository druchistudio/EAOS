import { useEffect, useRef, type ReactNode } from "react";
import { Button } from "@eaos/ui";
import {
  ADMIN_BORDER_STYLES,
  ADMIN_HOVER_PRESETS,
  ADMIN_SURFACE_KINDS,
  COMPONENT_CAPABILITIES,
  renderTreatment,
  toHex,
  type BorderStyle,
  type ComponentKind,
  type EditorId,
  type GradientDefinition,
  type GradientStop,
  type HoverPreset,
  type SurfaceKind,
  type TreatmentDefinition
} from "@eaos/ui/treatment";

const SURFACE_KIND_VALUES: readonly SurfaceKind[] = ["solid", "transparent", "translucent", "glass", "frosted", "gradient", "layered", "raised", "inset"];
const BORDER_STYLE_VALUES: readonly BorderStyle[] = ["solid", "dashed", "dotted", "gradient", "transparent", "directional"];
const HOVER_PRESET_VALUES: readonly HoverPreset[] = ["none", "lift", "glow", "brighten", "inset"];

export function TreatmentInspector({
  editor,
  component,
  treatment,
  onChange,
  onPreset,
  onReset,
  onResetSection,
  onGestureStart,
  presets,
  children
}: {
  editor: EditorId;
  component: ComponentKind;
  treatment: TreatmentDefinition;
  onChange: (next: TreatmentDefinition) => void;
  onPreset: (presetId: string) => void;
  onReset: () => void;
  onResetSection: (section: "surface" | "border" | "shadow" | "decoration" | "interaction") => void;
  onGestureStart: () => void;
  presets: readonly { id: string; name: string }[];
  children?: ReactNode;
}) {
  const gesture = useRef(false);
  useEffect(() => {
    const end = () => { gesture.current = false; };
    window.addEventListener("pointerup", end);
    window.addEventListener("keyup", end);
    return () => {
      window.removeEventListener("pointerup", end);
      window.removeEventListener("keyup", end);
    };
  }, []);

  function start() {
    if (gesture.current) return;
    gesture.current = true;
    onGestureStart();
  }

  function commit(next: TreatmentDefinition) {
    start();
    onChange(next);
  }

  const capability = COMPONENT_CAPABILITIES[component];
  const admin = editor === "admin";
  const surfaceKinds = withCurrent(admin ? ADMIN_SURFACE_KINDS : SURFACE_KIND_VALUES, treatment.surface.kind);
  const borderStyles = withCurrent(admin ? ADMIN_BORDER_STYLES : BORDER_STYLE_VALUES, treatment.border.style);
  const hoverPresets = withCurrent(admin ? ADMIN_HOVER_PRESETS : HOVER_PRESET_VALUES, treatment.interaction.hoverPreset);
  const rendered = renderTreatment({ definition: treatment, component, mode: "light", viewport: "regular" });
  const maxBlur = admin ? Math.min(16, capability.maxBlur) : capability.maxBlur;
  const maxElevation = admin ? Math.min(3, capability.maxElevation) : capability.maxElevation;

  return (
    <div className="vt-inspector">
      <label>
        Treatment preset
        <select
          aria-label="Treatment preset"
          value={presets.some((preset) => preset.id === treatment.presetId) ? treatment.presetId ?? "" : ""}
          onPointerDown={start}
          onKeyDown={start}
          onChange={(event) => onPreset(event.target.value)}
        >
          <option value="" disabled>Select a preset</option>
          {presets.map((preset) => <option key={preset.id} value={preset.id}>{preset.name}</option>)}
        </select>
      </label>
      {rendered.warnings.map((warning) => <p className="vt-warning" key={warning}>{warning}</p>)}
      <details className="vt-section" open>
        <summary>Surface</summary>
        <Button type="button" variant="outline" size="sm" onClick={() => onResetSection("surface")}>Reset surface</Button>
        <SelectField label="Surface type" value={treatment.surface.kind} options={surfaceKinds} onPointerDown={start} onChange={(kind) => {
          const gradient = treatment.surface.gradient ?? linearGradient("#2563eb", "#14b8a6");
          commit({ ...treatment, surface: { ...treatment.surface, kind: kind as SurfaceKind, gradient: kind === "gradient" || kind === "layered" ? gradient : treatment.surface.gradient } });
        }} />
        <ColorField label="Background color" value={treatment.surface.backgroundColor} onPointerDown={start} onChange={(backgroundColor) => commit({ ...treatment, surface: { ...treatment.surface, backgroundColor } })} />
        <Slider label="Opacity" min={0} max={1} step={0.01} value={treatment.surface.backgroundOpacity} onPointerDown={start} onChange={(backgroundOpacity) => commit({ ...treatment, surface: { ...treatment.surface, backgroundOpacity } })} />
        <Slider label="Backdrop blur" min={0} max={maxBlur} step={1} value={Math.min(treatment.surface.backdropBlurPx, maxBlur)} unit="px" disabled={maxBlur === 0} reason={maxBlur === 0 ? "This component keeps backdrop blur off so text stays sharp." : undefined} onPointerDown={start} onChange={(backdropBlurPx) => commit({ ...treatment, surface: { ...treatment.surface, backdropBlurPx } })} />
        <Slider label="Surface radius" min={0} max={40} step={1} value={treatment.surface.radiusPx} unit="px" onPointerDown={start} onChange={(radiusPx) => commit({ ...treatment, surface: { ...treatment.surface, radiusPx }, border: { ...treatment.border, radius: corners(radiusPx) } })} />
        <GradientEditor
          label="Background gradient"
          gradient={treatment.surface.gradient}
          allowMesh={!admin && capability.mesh}
          meshReason={admin ? "Mesh gradients are limited to Visual Studio." : capability.mesh ? undefined : "This component does not use mesh gradients."}
          onPointerDown={start}
          onChange={(gradient) => commit({ ...treatment, surface: { ...treatment.surface, gradient } })}
        />
      </details>
      <details className="vt-section" open>
        <summary>Border</summary>
        <Button type="button" variant="outline" size="sm" onClick={() => onResetSection("border")}>Reset border</Button>
        <SelectField label="Border type" value={treatment.border.style} options={borderStyles} onPointerDown={start} onChange={(style) => {
          const borderStyle = style as BorderStyle;
          const gradient = treatment.border.gradient ?? linearGradient("#22d3ee", "#c084fc");
          commit({ ...treatment, border: { ...treatment.border, style: borderStyle, gradient: borderStyle === "gradient" || borderStyle === "directional" ? gradient : treatment.border.gradient } });
        }} />
        <Slider label="Border width" min={0} max={8} step={1} value={treatment.border.widthPx} unit="px" onPointerDown={start} onChange={(widthPx) => commit({ ...treatment, border: { ...treatment.border, widthPx } })} />
        <ColorField label="Border color" value={treatment.border.color} onPointerDown={start} onChange={(color) => commit({ ...treatment, border: { ...treatment.border, color } })} />
        {(treatment.border.style === "gradient" || treatment.border.style === "directional") && (
          <>
            <GradientEditor label="Border gradient" gradient={treatment.border.gradient} allowMesh={false} meshReason="Border gradients use linear, radial, or conic stops." onPointerDown={start} onChange={(gradient) => commit({ ...treatment, border: { ...treatment.border, gradient } })} />
            <Slider label="Gradient angle" min={0} max={360} step={1} value={treatment.border.gradient?.type === "linear" || treatment.border.gradient?.type === "conic" ? treatment.border.gradient.angle : 135} unit="°" onPointerDown={start} onChange={(angle) => {
              const gradient = treatment.border.gradient?.type === "linear" || treatment.border.gradient?.type === "conic"
                ? { ...treatment.border.gradient, angle }
                : { type: "linear" as const, angle, stops: [{ color: "#22d3ee", position: 0 }, { color: "#c084fc", position: 100 }] };
              commit({ ...treatment, border: { ...treatment.border, gradient } });
            }} />
          </>
        )}
        <Slider label="Border radius" min={0} max={40} step={1} value={treatment.border.radius.topLeft} unit="px" onPointerDown={start} onChange={(value) => commit({ ...treatment, border: { ...treatment.border, radius: corners(value) } })} />
        {!admin && (
          <div className="vt-field">
            <span>Per-side width</span>
            {(["top", "right", "bottom", "left"] as const).map((side) => (
              <Slider key={side} label={`${side} border`} min={0} max={8} step={1} value={treatment.border.sides?.[side] ?? treatment.border.widthPx} unit="px" onPointerDown={start} onChange={(value) => commit({
                ...treatment,
                border: {
                  ...treatment.border,
                  sides: {
                    top: treatment.border.sides?.top ?? treatment.border.widthPx,
                    right: treatment.border.sides?.right ?? treatment.border.widthPx,
                    bottom: treatment.border.sides?.bottom ?? treatment.border.widthPx,
                    left: treatment.border.sides?.left ?? treatment.border.widthPx,
                    [side]: value
                  }
                }
              })} />
            ))}
          </div>
        )}
      </details>
      <details className="vt-section" open>
        <summary>Shadow and glow</summary>
        <Button type="button" variant="outline" size="sm" onClick={() => onResetSection("shadow")}>Reset shadow and glow</Button>
        <Slider label="Elevation" min={0} max={maxElevation} step={1} value={Math.min(treatment.surface.elevation, maxElevation)} disabled={maxElevation === 0} reason={maxElevation === 0 ? "This component keeps elevation restrained." : undefined} onPointerDown={start} onChange={(elevation) => commit({ ...treatment, surface: { ...treatment.surface, elevation }, shadow: { ...treatment.shadow, layers: [] } })} />
        {!admin && (
          <>
            <Slider label="X offset" min={-40} max={40} step={1} value={treatment.shadow.layers[0]?.offsetX ?? 0} unit="px" onPointerDown={start} onChange={(offsetX) => commit(setPrimaryLayer(treatment, { offsetX }))} />
            <Slider label="Y offset" min={-40} max={40} step={1} value={treatment.shadow.layers[0]?.offsetY ?? 8} unit="px" onPointerDown={start} onChange={(offsetY) => commit(setPrimaryLayer(treatment, { offsetY }))} />
            <Slider label="Blur" min={0} max={80} step={1} value={treatment.shadow.layers[0]?.blur ?? 16} unit="px" onPointerDown={start} onChange={(blur) => commit(setPrimaryLayer(treatment, { blur }))} />
            <Slider label="Spread" min={-20} max={40} step={1} value={treatment.shadow.layers[0]?.spread ?? 0} unit="px" onPointerDown={start} onChange={(spread) => commit(setPrimaryLayer(treatment, { spread }))} />
            <ColorField label="Shadow color" value={treatment.shadow.layers[0]?.color ?? "#0f1724"} onPointerDown={start} onChange={(color) => commit(setPrimaryLayer(treatment, { color }))} />
          </>
        )}
        <ColorField label="Glow color" value={treatment.shadow.glow?.color ?? "#8b5cf6"} disabled={!capability.glow} reason={capability.glow ? undefined : "This component does not use glow."} onPointerDown={start} onChange={(color) => commit(setGlow(treatment, { color }))} />
        <Slider label="Glow intensity" min={0} max={1} step={0.01} value={treatment.shadow.glow?.intensity ?? 0} disabled={!capability.glow} reason={capability.glow ? undefined : "This component does not use glow."} onPointerDown={start} onChange={(intensity) => commit(setGlow(treatment, { intensity }))} />
        <Check label="Inner glow" checked={treatment.shadow.glow?.inner ?? false} disabled={!capability.glow} reason={capability.glow ? undefined : "This component does not use glow."} onPointerDown={start} onChange={(inner) => commit(setGlow(treatment, { inner }))} />
        <Check label="Outer glow" checked={treatment.shadow.glow?.outer ?? false} disabled={!capability.glow} reason={capability.glow ? undefined : "This component does not use glow."} onPointerDown={start} onChange={(outer) => commit(setGlow(treatment, { outer }))} />
        {!admin && (
          capability.neumorphic ? (
            <>
              <Check label="Neumorphic shadow" checked={treatment.shadow.neumorphic !== null} onPointerDown={start} onChange={(enabled) => commit({
                ...treatment,
                shadow: {
                  ...treatment.shadow,
                  neumorphic: enabled ? { mode: "raised", distance: 7, blur: 16, intensity: 0.7, angle: 135, scheme: "auto" } : null
                }
              })} />
              {treatment.shadow.neumorphic && (
                <>
                  <SelectField label="Neumorphic mode" value={treatment.shadow.neumorphic.mode} options={["raised", "inset"]} onPointerDown={start} onChange={(mode) => commit({ ...treatment, shadow: { ...treatment.shadow, neumorphic: { ...treatment.shadow.neumorphic!, mode: mode as "raised" | "inset" } } })} />
                  <Slider label="Shadow distance" min={1} max={24} step={1} value={treatment.shadow.neumorphic.distance} unit="px" onPointerDown={start} onChange={(distance) => commit({ ...treatment, shadow: { ...treatment.shadow, neumorphic: { ...treatment.shadow.neumorphic!, distance } } })} />
                  <Slider label="Shadow blur" min={2} max={48} step={1} value={treatment.shadow.neumorphic.blur} unit="px" onPointerDown={start} onChange={(blur) => commit({ ...treatment, shadow: { ...treatment.shadow, neumorphic: { ...treatment.shadow.neumorphic!, blur } } })} />
                  <Slider label="Shadow intensity" min={0} max={1} step={0.01} value={treatment.shadow.neumorphic.intensity} onPointerDown={start} onChange={(intensity) => commit({ ...treatment, shadow: { ...treatment.shadow, neumorphic: { ...treatment.shadow.neumorphic!, intensity } } })} />
                </>
              )}
            </>
          ) : <p className="vt-hint">Neumorphic shadows are unavailable here so the focus outline stays visible.</p>
        )}
      </details>
      {!admin && (
        <details className="vt-section" open>
          <summary>Decorations</summary>
          <Button type="button" variant="outline" size="sm" onClick={() => onResetSection("decoration")}>Reset decorations</Button>
          {capability.decoration ? (
            <>
              <Check label="Gradient overlay" checked={treatment.decoration.gradientOverlay !== null} onPointerDown={start} onChange={(enabled) => commit({ ...treatment, decoration: { ...treatment.decoration, gradientOverlay: enabled ? linearGradient("#ffffff", "#93c5fd") : null } })} />
              <Check label="Noise texture" checked={treatment.decoration.noise} onPointerDown={start} onChange={(noise) => commit({ ...treatment, decoration: { ...treatment.decoration, noise, noiseOpacity: noise ? 0.15 : 0 } })} />
              <Check label="Inner highlight" checked={treatment.decoration.innerHighlight} onPointerDown={start} onChange={(innerHighlight) => commit({ ...treatment, decoration: { ...treatment.decoration, innerHighlight } })} />
              <SelectField label="Decorative shape" value={treatment.decoration.shape} options={["none", "orb", "band", "corner"]} onPointerDown={start} onChange={(shape) => commit({ ...treatment, decoration: { ...treatment.decoration, shape: shape as TreatmentDefinition["decoration"]["shape"] } })} />
              <Slider label="Decoration opacity" min={0} max={1} step={0.01} value={treatment.decoration.opacity} onPointerDown={start} onChange={(opacity) => commit({ ...treatment, decoration: { ...treatment.decoration, opacity } })} />
            </>
          ) : <p className="vt-hint">Decorative overlays are unavailable on this component so they cannot cover text or controls.</p>}
        </details>
      )}
      <details className="vt-section" open>
        <summary>Interactions</summary>
        <Button type="button" variant="outline" size="sm" onClick={() => onResetSection("interaction")}>Reset interactions</Button>
        <SelectField label="Hover preset" value={treatment.interaction.hoverPreset} options={hoverPresets} onPointerDown={start} onChange={(value) => commit({ ...treatment, interaction: hoverFromPreset(treatment, value as HoverPreset) })} />
        <Slider label="Transition duration" min={0} max={600} step={10} value={treatment.interaction.durationMs} unit="ms" onPointerDown={start} onChange={(durationMs) => commit({ ...treatment, interaction: { ...treatment.interaction, durationMs } })} />
        <SelectField label="Easing" value={treatment.interaction.easing} options={["ease", "ease-in", "ease-out", "ease-in-out", "linear"]} onPointerDown={start} onChange={(easing) => commit({ ...treatment, interaction: { ...treatment.interaction, easing: easing as TreatmentDefinition["interaction"]["easing"] } })} />
        {capability.transform && !admin ? (
          <Slider label="Hover lift" min={-4} max={4} step={1} value={treatment.interaction.hover?.translateY ?? 0} unit="px" onPointerDown={start} onChange={(translateY) => commit({ ...treatment, interaction: { ...treatment.interaction, hover: { ...treatment.interaction.hover, translateY } } })} />
        ) : <p className="vt-hint">{admin ? "Transform effects stay in Visual Studio." : "This component does not move on hover."}</p>}
      </details>
      <details className="vt-section" open>
        <summary>Advanced</summary>
        <ColorField label="Dark surface color" value={treatment.dark?.surface?.backgroundColor ?? treatment.surface.backgroundColor} onPointerDown={start} onChange={(backgroundColor) => commit({ ...treatment, dark: { ...treatment.dark, surface: { ...treatment.dark?.surface, backgroundColor } } })} />
        <Slider label="Compact blur" min={0} max={maxBlur} step={1} value={treatment.responsive.compact?.surface?.backdropBlurPx ?? treatment.surface.backdropBlurPx} unit="px" disabled={maxBlur === 0} reason={maxBlur === 0 ? "Compact preview keeps blur off for this component." : undefined} onPointerDown={start} onChange={(backdropBlurPx) => commit({ ...treatment, responsive: { ...treatment.responsive, compact: { ...treatment.responsive.compact, surface: { ...treatment.responsive.compact?.surface, backdropBlurPx } } } })} />
        <Slider label="Wide radius" min={0} max={40} step={1} value={treatment.responsive.wide?.surface?.radiusPx ?? treatment.surface.radiusPx} unit="px" onPointerDown={start} onChange={(radiusPx) => commit({ ...treatment, responsive: { ...treatment.responsive, wide: { ...treatment.responsive.wide, surface: { ...treatment.responsive.wide?.surface, radiusPx } } } })} />
        <p className="vt-hint">Component restrictions follow the {component} capability. Focus outlines stay visible.</p>
        <button type="button" className="secondary full-width" onClick={onReset}>Reset complete treatment</button>
      </details>
      {children}
    </div>
  );
}

function GradientEditor({
  label,
  gradient,
  allowMesh,
  meshReason,
  onChange,
  onPointerDown
}: {
  label: string;
  gradient: GradientDefinition | null;
  allowMesh: boolean;
  meshReason?: string;
  onChange: (gradient: GradientDefinition | null) => void;
  onPointerDown: () => void;
}) {
  const stops = gradient && gradient.type !== "mesh" ? gradient.stops : gradient?.type === "mesh" ? gradient.layers[0]?.stops ?? [] : [];
  return (
    <div className="vt-field">
      <span>{label}</span>
      {!gradient && <button type="button" onPointerDown={onPointerDown} onClick={() => onChange(linearGradient("#2563eb", "#14b8a6"))}>Add gradient</button>}
      {gradient?.type === "mesh" && <p className="vt-hint">Mesh gradient with {gradient.layers.length} layers.</p>}
      {gradient && gradient.type !== "mesh" && (
        <div className="vt-stops">
          {stops.map((stop, index) => (
            <div className="vt-stop" key={`${stop.position}-${index}`}>
              <ColorField label={`Stop ${index + 1} color`} value={stop.color} onPointerDown={onPointerDown} onChange={(color) => onChange(updateStop(gradient, index, { color }))} />
              <Slider label={`Stop ${index + 1} position`} min={0} max={100} step={1} value={stop.position} unit="%" onPointerDown={onPointerDown} onChange={(position) => onChange(updateStop(gradient, index, { position }))} />
              <button type="button" disabled={stops.length <= 2} onClick={() => onChange(removeStop(gradient, index))}>Remove stop</button>
            </div>
          ))}
          <button type="button" disabled={stops.length >= 6} onClick={() => onChange(addStop(gradient))}>Add color stop</button>
        </div>
      )}
      {allowMesh ? <button type="button" onClick={() => onChange(meshGradient())}>Use mesh gradient</button> : meshReason ? <p className="vt-hint">{meshReason}</p> : null}
      {gradient && <button type="button" onClick={() => onChange(null)}>Remove gradient</button>}
    </div>
  );
}

function Slider({ label, value, min, max, step, unit = "", disabled, reason, onChange, onPointerDown }: {
  label: string; value: number; min: number; max: number; step: number; unit?: string; disabled?: boolean; reason?: string; onChange: (value: number) => void; onPointerDown: () => void;
}) {
  return (
    <label className="field-row">
      {label} <b>{value}{unit}</b>
      <input type="range" aria-label={label} min={min} max={max} step={step} value={value} disabled={disabled} onPointerDown={onPointerDown} onKeyDown={onPointerDown} onChange={(event) => onChange(Number(event.target.value))} />
      {disabled && reason ? <span className="vt-hint">{reason}</span> : null}
    </label>
  );
}

function ColorField({ label, value, disabled, reason, onChange, onPointerDown }: {
  label: string; value: string; disabled?: boolean; reason?: string; onChange: (value: string) => void; onPointerDown: () => void;
}) {
  const hex = toHex(value);
  return (
    <label className="color-field">
      {label}
      <div>
        <input type="color" aria-label={label} value={hex} disabled={disabled} onPointerDown={onPointerDown} onChange={(event) => onChange(event.target.value)} />
        <code>{hex.toUpperCase()}</code>
      </div>
      {disabled && reason ? <span className="vt-hint">{reason}</span> : null}
    </label>
  );
}

function SelectField({ label, value, options, onChange, onPointerDown }: {
  label: string; value: string; options: readonly string[]; onChange: (value: string) => void; onPointerDown: () => void;
}) {
  return (
    <label>
      {label}
      <select aria-label={label} value={value} onPointerDown={onPointerDown} onKeyDown={onPointerDown} onChange={(event) => onChange(event.target.value)}>
        {options.map((option) => <option key={option} value={option}>{option}</option>)}
      </select>
    </label>
  );
}

function Check({ label, checked, disabled, reason, onChange, onPointerDown }: {
  label: string; checked: boolean; disabled?: boolean; reason?: string; onChange: (checked: boolean) => void; onPointerDown: () => void;
}) {
  return (
    <label>
      <span><input type="checkbox" aria-label={label} checked={checked} disabled={disabled} onPointerDown={onPointerDown} onChange={(event) => onChange(event.target.checked)} /> {label}</span>
      {disabled && reason ? <span className="vt-hint">{reason}</span> : null}
    </label>
  );
}

function corners(value: number) {
  return { topLeft: value, topRight: value, bottomRight: value, bottomLeft: value };
}

function linearGradient(from: string, to: string): GradientDefinition {
  return { type: "linear", angle: 135, stops: [{ color: from, position: 0 }, { color: to, position: 100 }] };
}

function meshGradient(): GradientDefinition {
  return {
    type: "mesh",
    layers: [
      { type: "radial", positionX: 20, positionY: 20, stops: [{ color: "#f0abfc", position: 0 }, { color: "#312e81", position: 70 }] },
      { type: "linear", angle: 160, stops: [{ color: "#312e81", position: 0 }, { color: "#0f766e", position: 100 }] }
    ]
  };
}

function updateStop(gradient: GradientDefinition, index: number, patch: Partial<GradientStop>): GradientDefinition {
  if (gradient.type === "mesh") return gradient;
  const stops = gradient.stops.map((stop, stopIndex) => stopIndex === index ? { ...stop, ...patch } : stop);
  return { ...gradient, stops };
}

function addStop(gradient: GradientDefinition): GradientDefinition {
  if (gradient.type === "mesh" || gradient.stops.length >= 6) return gradient;
  return { ...gradient, stops: [...gradient.stops, { color: "#ffffff", position: 100 }] };
}

function removeStop(gradient: GradientDefinition, index: number): GradientDefinition {
  if (gradient.type === "mesh" || gradient.stops.length <= 2) return gradient;
  return { ...gradient, stops: gradient.stops.filter((_, stopIndex) => stopIndex !== index) };
}

function setPrimaryLayer(treatment: TreatmentDefinition, patch: Partial<TreatmentDefinition["shadow"]["layers"][number]>): TreatmentDefinition {
  const current = treatment.shadow.layers[0] ?? { id: "primary", inset: false, offsetX: 0, offsetY: 8, blur: 16, spread: 0, color: "#0f1724", opacity: 0.18 };
  return { ...treatment, surface: { ...treatment.surface, elevation: 0 }, shadow: { ...treatment.shadow, layers: [{ ...current, ...patch }] } };
}

function setGlow(treatment: TreatmentDefinition, patch: Partial<NonNullable<TreatmentDefinition["shadow"]["glow"]>>): TreatmentDefinition {
  const current = treatment.shadow.glow ?? { color: "#8b5cf6", intensity: 0.6, inner: false, outer: true };
  const glow = { ...current, ...patch };
  return { ...treatment, shadow: { ...treatment.shadow, glow: glow.inner || glow.outer ? glow : null } };
}

function hoverFromPreset(treatment: TreatmentDefinition, preset: HoverPreset): TreatmentDefinition["interaction"] {
  if (preset === "none") return { ...treatment.interaction, hoverPreset: preset, hover: null };
  if (preset === "lift") return { ...treatment.interaction, hoverPreset: preset, hover: { translateY: -2 } };
  if (preset === "glow") return { ...treatment.interaction, hoverPreset: preset, hover: { glowIntensity: 0.9 } };
  if (preset === "brighten") return { ...treatment.interaction, hoverPreset: preset, hover: { backgroundOpacity: Math.min(1, treatment.surface.backgroundOpacity + 0.12) } };
  return { ...treatment.interaction, hoverPreset: preset, hover: { translateY: 1 } };
}

function withCurrent<T extends string>(options: readonly T[], current: string): readonly string[] {
  return options.includes(current as T) ? options : [current, ...options];
}
