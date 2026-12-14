import { useEffect, useState } from "react";
import { Button } from "@eaos/ui";
import {
  cloneTreatment,
  createStudioDocument,
  findPreset,
  listPresets,
  nextCustomPresetId,
  readTreatmentDocument,
  validateTreatment,
  writeTreatmentDocument,
  type StudioElement,
  type TreatmentDefinition,
  type TreatmentDocument,
  type TreatmentMode,
  type TreatmentViewport
} from "@eaos/ui/treatment";
import { AnalyticsCard } from "./AnalyticsCard";
import { TreatmentInspector } from "./TreatmentInspector";
import "./treatment-screen.css";

export function StudioTreatmentScreen() {
  const [document, setDocument] = useState<TreatmentDocument>(() => readTreatmentDocument("studio"));
  const [selectedId, setSelectedId] = useState(document.elements[0]?.id ?? "");
  const [history, setHistory] = useState<TreatmentDocument[]>([]);
  const [future, setFuture] = useState<TreatmentDocument[]>([]);
  const [mode, setMode] = useState<TreatmentMode>("light");
  const [viewport, setViewport] = useState<TreatmentViewport>("regular");
  const [presetName, setPresetName] = useState("North glass");
  const [notice, setNotice] = useState("Visual Studio stores treatments separately from the Admin theme.");

  useEffect(() => { writeTreatmentDocument(document); }, [document]);

  const selected = document.elements.find((element) => element.id === selectedId) ?? document.elements[0];
  const pageColor = mode === "dark" ? "#0f1724" : "#e8eef6";
  const presets = [
    ...listPresets().map((preset) => ({ id: preset.id, name: preset.name })),
    ...document.customPresets.map((preset) => ({ id: preset.id, name: preset.name }))
  ];

  function remember() {
    setHistory((current) => [...current, document].slice(-30));
    setFuture([]);
  }

  function replaceSelected(treatment: TreatmentDefinition, originPresetId = selected?.originPresetId ?? "") {
    if (!selected) return;
    setDocument({
      ...document,
      elements: document.elements.map((element) => element.id === selected.id ? { ...element, originPresetId, treatment: { ...treatment, id: element.id } } : element)
    });
  }

  function originFor(element: StudioElement): TreatmentDefinition {
    const custom = document.customPresets.find((preset) => preset.id === element.originPresetId);
    const preset = custom ?? findPreset(element.originPresetId);
    if (!preset) return { ...element.treatment };
    return { ...cloneTreatment(preset.treatment), id: element.id, presetId: element.originPresetId };
  }

  function undo() {
    setHistory((current) => {
      const previous = current[current.length - 1];
      if (!previous) return current;
      setFuture((upcoming) => [document, ...upcoming].slice(0, 30));
      setDocument(previous);
      return current.slice(0, -1);
    });
  }

  function redo() {
    setFuture((current) => {
      const next = current[0];
      if (!next) return current;
      setHistory((past) => [...past, document].slice(-30));
      setDocument(next);
      return current.slice(1);
    });
  }

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (!(event.ctrlKey || event.metaKey)) return;
      const target = event.target;
      if (target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement || target instanceof HTMLSelectElement) return;
      if (event.key.toLowerCase() === "z" && !event.shiftKey) {
        event.preventDefault();
        undo();
      } else if (event.key.toLowerCase() === "y" || (event.key.toLowerCase() === "z" && event.shiftKey)) {
        event.preventDefault();
        redo();
      }
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  });

  function applyPreset(presetId: string) {
    const custom = document.customPresets.find((preset) => preset.id === presetId);
    const catalogue = findPreset(presetId);
    const source = custom?.treatment ?? catalogue?.treatment;
    if (!source || !selected) return;
    replaceSelected(cloneTreatment(source), presetId);
    setNotice(`Applied ${custom?.name ?? catalogue?.name ?? presetId}.`);
  }

  function savePreset() {
    const name = presetName.trim();
    if (!selected || name.length === 0) {
      setNotice("Enter a preset name before saving.");
      return;
    }
    const id = nextCustomPresetId(document.customPresets);
    const treatment = { ...cloneTreatment(selected.treatment), id, presetId: id };
    const validated = validateTreatment(treatment);
    if (!validated.ok) {
      setNotice(validated.issues[0]?.message ?? "This treatment cannot be saved.");
      return;
    }
    remember();
    setDocument({
      ...document,
      customPresets: [...document.customPresets, { id, name, description: "Saved from Visual Studio.", treatment: validated.value }]
    });
    setNotice(`Saved preset ${name}. Select another element and apply it.`);
  }

  if (!selected) return null;

  return (
    <section data-screen="visual-studio">
      <div className="page-heading">
        <div>
          <div className="eyebrow">DRUCHI STUDIO</div>
          <h1>Visual Studio</h1>
          <p>Select an element, customize its treatment, and reuse the same preset on another element.</p>
        </div>
      </div>
      <p className="vt-context">{notice}</p>
      <div className="vt-studio">
        <div>
          <div className="vt-toolbar">
            <button type="button" aria-pressed={mode === "light"} onClick={() => setMode("light")}>Light</button>
            <button type="button" aria-pressed={mode === "dark"} onClick={() => setMode("dark")}>Dark</button>
            {(["compact", "regular", "wide"] as const).map((value) => (
              <button key={value} type="button" aria-pressed={viewport === value} onClick={() => setViewport(value)}>{value}</button>
            ))}
            <button type="button" onClick={undo} disabled={history.length === 0}>Undo</button>
            {history.length === 0 ? <span className="vt-hint">Nothing to undo.</span> : null}
            <button type="button" onClick={redo} disabled={future.length === 0}>Redo</button>
            {future.length === 0 ? <span className="vt-hint">Nothing to redo.</span> : null}
          </div>
          <div className="vt-canvas" data-viewport={viewport} style={{ background: pageColor }}>
            <div className="vt-gallery">
              {document.elements.map((element) => (
                <AnalyticsCard
                  key={element.id}
                  label={element.label}
                  treatment={element.treatment}
                  mode={mode}
                  viewport={viewport}
                  pageColor={pageColor}
                  selected={element.id === selected.id}
                  onSelect={() => setSelectedId(element.id)}
                />
              ))}
            </div>
          </div>
        </div>
        <TreatmentInspector
          editor="studio"
          component={selected.component}
          treatment={selected.treatment}
          presets={presets}
          onGestureStart={remember}
          onChange={(treatment) => replaceSelected(treatment)}
          onPreset={applyPreset}
          onReset={() => { remember(); replaceSelected(originFor(selected)); }}
          onResetSection={(section) => {
            const origin = originFor(selected);
            remember();
            replaceSelected({ ...selected.treatment, [section]: origin[section] });
          }}
        >
          <div className="vt-section">
            <label>
              Preset name
              <input aria-label="Preset name" value={presetName} onChange={(event) => setPresetName(event.target.value)} />
            </label>
            <Button variant="success" type="button" className="full-width" onClick={savePreset}>Save preset</Button>
            <button type="button" className="secondary full-width" onClick={() => { remember(); setDocument({ ...document, clipboard: cloneTreatment(selected.treatment) }); setNotice("Treatment copied."); }}>Copy treatment</button>
            <button type="button" className="secondary full-width" disabled={document.clipboard === null} onClick={() => {
              if (!document.clipboard) return;
              remember();
              replaceSelected(cloneTreatment(document.clipboard), selected.originPresetId);
              setNotice("Copied treatment applied.");
            }}>Apply copied treatment</button>
            {document.clipboard === null ? <p className="vt-hint">Copy a treatment before applying it to another element.</p> : null}
            <button type="button" className="secondary full-width" onClick={() => { remember(); setDocument(createStudioDocument()); setNotice("Studio treatments reset. The Admin theme was not changed."); }}>Reset studio document</button>
          </div>
        </TreatmentInspector>
      </div>
    </section>
  );
}
