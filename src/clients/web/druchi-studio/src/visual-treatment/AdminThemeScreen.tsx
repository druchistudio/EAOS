import { useEffect, useRef, useState } from "react";
import { Button, DataTable, Input, Select, useTheme } from "@eaos/ui";
import {
  ADMIN_APPROVED_PRESET_IDS,
  adminSlot,
  cloneTreatment,
  createAdminDocument,
  findPreset,
  presetSelectionIssue,
  readTreatmentDocument,
  writeTreatmentDocument,
  type AdminOverrideKind,
  type AdminSlot,
  type ApplicationThemeClient,
  type TreatmentDefinition,
  type TreatmentDocument,
  type TreatmentMode
} from "@eaos/ui/treatment";
import { Surface } from "@eaos/ui/treatment";
import { inr } from "./money";
import { TreatmentInspector } from "./TreatmentInspector";
import "./treatment-screen.css";

const rows = [
  { id: "north", region: "North warehouse", amount: 420000 },
  { id: "west", region: "West retail", amount: 315500 },
  { id: "south", region: "South distribution", amount: 280750 }
];

const ADMIN_THEME_APPLICATIONS = {
  commerce: "DruChi Commerce",
  academy: "DruChi Academy"
} as const;

type ApplicationThemeCode = keyof typeof ADMIN_THEME_APPLICATIONS;

function applicationThemeLabel(applicationCode: ApplicationThemeCode): string {
  return ADMIN_THEME_APPLICATIONS[applicationCode];
}

export function AdminThemeScreen({ client = null }: { client?: ApplicationThemeClient | null }) {
  const theme = useTheme();
  const [document, setDocument] = useState<TreatmentDocument>(() => readTreatmentDocument("admin"));
  const [history, setHistory] = useState<TreatmentDocument[]>([]);
  const [overrideKind, setOverrideKind] = useState<AdminOverrideKind | "">("");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [applicationCode, setApplicationCode] = useState<ApplicationThemeCode>("commerce");
  const [remote, setRemote] = useState<{ id: string; eTag: string } | null>(null);
  const [notice, setNotice] = useState("Admin theme settings stay separate from Visual Studio and the CMS theme.");
  const pageRef = useRef<HTMLDivElement>(null);
  const dialogRef = useRef<HTMLDivElement>(null);
  const sawApplication = useRef(false);
  const admin = document.admin;

  useEffect(() => { writeTreatmentDocument(document); }, [document]);

  useEffect(() => {
    if (!client) return;
    const replaceMissing = sawApplication.current;
    sawApplication.current = true;
    const controller = new AbortController();
    client.load(applicationCode, controller.signal).then((result) => {
      if (controller.signal.aborted) return;
      if (result.status === "ready") {
        setDocument(result.theme.document);
        setRemote({ id: result.theme.id, eTag: result.theme.eTag });
        setNotice(`Loaded the saved ${applicationThemeLabel(applicationCode)} theme.`);
        return;
      }
      setRemote(null);
      if (result.status === "missing") {
        if (replaceMissing) setDocument(createAdminDocument());
        setNotice(`${applicationThemeLabel(applicationCode)} has no saved theme yet.`);
        return;
      }
      if (result.status === "invalid") {
        setDocument(createAdminDocument());
        setNotice(`The stored ${applicationThemeLabel(applicationCode)} theme was not usable. The editor is using a safe admin theme.`);
        return;
      }
      setNotice(result.message);
    }).catch(() => {
      if (!controller.signal.aborted) setNotice("The application theme could not be loaded.");
    });
    return () => controller.abort();
  }, [applicationCode, client]);

  useEffect(() => {
    const page = pageRef.current;
    if (!dialogOpen) {
      page?.removeAttribute("inert");
      return;
    }
    const dom = window.document;
    const returnTo = dom.activeElement instanceof HTMLElement ? dom.activeElement : null;
    page?.setAttribute("inert", "");
    const root = dialogRef.current;
    const focusable = () => root
      ? [...root.querySelectorAll<HTMLElement>("button, [href], input, select, textarea, [tabindex]:not([tabindex='-1'])")].filter((item) => !item.hasAttribute("disabled"))
      : [];
    focusable()[0]?.focus();
    function containFocus(event: FocusEvent) {
      if (!root || (event.target instanceof Node && root.contains(event.target))) return;
      focusable()[0]?.focus();
    }
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        event.preventDefault();
        setDialogOpen(false);
        return;
      }
      if (event.key !== "Tab") return;
      const items = focusable();
      const first = items[0];
      const last = items[items.length - 1];
      if (!first || !last) {
        event.preventDefault();
        return;
      }
      if (event.shiftKey && dom.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && dom.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    }
    dom.addEventListener("focusin", containFocus);
    window.addEventListener("keydown", onKey);
    return () => {
      dom.removeEventListener("focusin", containFocus);
      window.removeEventListener("keydown", onKey);
      page?.removeAttribute("inert");
      returnTo?.focus();
    };
  }, [dialogOpen]);

  if (!admin) return null;
  const slot = admin.slots[admin.activeSlot];
  const page = slot.pageBackground[admin.mode];
  const editing = overrideKind ? slot.overrides[overrideKind] ?? slot.treatment : slot.treatment;
  const approved = ADMIN_APPROVED_PRESET_IDS.map((id) => ({ id, name: findPreset(id)?.name ?? id }));

  function remember() {
    setHistory((current) => [...current, document].slice(-30));
  }

  function updateSlot(next: AdminSlot) {
    if (!admin) return;
    setDocument({
      ...document,
      admin: { ...admin, slots: { ...admin.slots, [admin.activeSlot]: next } }
    });
  }

  function setMode(mode: TreatmentMode) {
    if (!admin) return;
    setDocument({ ...document, admin: { ...admin, mode } });
  }

  function selectPreset(presetId: string) {
    const issue = presetSelectionIssue("admin", presetId);
    if (issue) {
      setNotice(issue);
      return;
    }
    const preset = findPreset(presetId);
    if (!preset) return;
    updateSlot({
      ...adminSlot(presetId, slot.name),
      overrides: {}
    });
    setOverrideKind("");
    setNotice(`${preset.name} applied to ${slot.name}.`);
  }

  function changeTreatment(next: TreatmentDefinition) {
    if (overrideKind) {
      updateSlot({ ...slot, overrides: { ...slot.overrides, [overrideKind]: { ...next, id: `${slot.treatment.id}-${overrideKind}` } } });
      return;
    }
    updateSlot({ ...slot, treatment: next });
  }

  function saveTheme() {
    const payload = { ...document, context: "admin" as const, elements: [], customPresets: [], clipboard: null };
    writeTreatmentDocument(payload);
    if (!client || !admin) {
      setNotice("Admin theme saved in this browser.");
      return;
    }
    const current = remote;
    client.save(applicationCode, payload, current).then((saved) => {
      setRemote({ id: saved.id, eTag: saved.eTag });
      setNotice(`${applicationThemeLabel(applicationCode)} theme saved. Visual Studio and the CMS theme were not changed.`);
    }).catch(() => {
      setNotice("Saved in this browser. The server did not accept the application theme.");
    });
  }

  function treatmentFor(kind: AdminOverrideKind | "dialog") {
    if (kind !== "dialog" && slot.overrides[kind]) return slot.overrides[kind];
    return slot.treatment;
  }

  return (
    <section data-screen="admin-theme">
      <div ref={pageRef}>
      <div className="page-heading">
        <div>
          <div className="eyebrow">ADMIN THEME</div>
          <h1>Admin Theme Designer</h1>
          <p>This editor stores a Visual Treatment document. It does not select the Admin runtime theme. Runtime Theme Mode and Admin Theme are in the Info Panel Settings tab.</p>
        </div>
        <Button variant="success" type="button" onClick={saveTheme}>Save theme</Button>
      </div>
      <p className="vt-context">Theme context: {theme.context}. {notice}</p>
      <div className="vt-admin">
        <div className="vt-dashboard" style={{ background: page }}>
          <Surface className="vt-side vt-panel" component="panel" treatment={treatmentFor("panel")} mode={admin.mode} pageColor={page}>
            <strong>DruChi Admin</strong>
            <span>Overview</span>
            <span>Receipts</span>
            <span>Inventory</span>
            <span>Reports</span>
          </Surface>
          <div className="vt-main">
            <Surface className="vt-top vt-panel" component="panel" treatment={treatmentFor("panel")} mode={admin.mode} pageColor={page}>
              <strong>April operations</strong>
              <span>{slot.name}</span>
            </Surface>
            <div className="vt-kpis">
              <Kpi label="Net revenue" value={inr.format(1248600)} treatment={treatmentFor("card")} mode={admin.mode} page={page} />
              <Kpi label="Orders" value="1,284" treatment={treatmentFor("card")} mode={admin.mode} page={page} />
              <Kpi label="Outstanding" value={inr.format(315500)} treatment={treatmentFor("card")} mode={admin.mode} page={page} />
            </div>
            <Surface className="vt-panel" component="panel" treatment={treatmentFor("panel")} mode={admin.mode} pageColor={page}>
              <strong>Collections</strong>
              <div className="vt-bars" aria-hidden="true">
                <i style={{ height: "42%" }} /><i style={{ height: "68%" }} /><i style={{ height: "54%" }} /><i style={{ height: "86%" }} /><i style={{ height: "73%" }} /><i style={{ height: "91%" }} />
              </div>
            </Surface>
            <div className="vt-panel">
              <DataTable
                label="Regional collections"
                data={rows}
                getRowId={(row) => row.id}
                treatment={treatmentFor("table")}
                treatmentMode={admin.mode}
                treatmentPage={page}
                columns={[
                  { id: "region", header: "Region", accessor: (row) => row.region },
                  { id: "amount", header: "Amount", accessor: (row) => inr.format(row.amount) }
                ]}
              />
            </div>
            <Surface className="vt-panel" component="form" treatment={treatmentFor("form")} mode={admin.mode} pageColor={page}>
              <strong>Receipt</strong>
              <div className="vt-form">
                <label>Payer<Input aria-label="Payer" value="West retail" treatment={treatmentFor("form")} treatmentMode={admin.mode} treatmentPage={page} readOnly /></label>
                <label>Channel
                  <Select aria-label="Channel" value="upi" treatment={treatmentFor("form")} treatmentMode={admin.mode} treatmentPage={page}>
                    <option value="upi">UPI</option>
                    <option value="neft">NEFT</option>
                  </Select>
                </label>
                <div className="vt-inline">
                  <Button treatment={treatmentFor("button")} treatmentMode={admin.mode} treatmentPage={page}>Record receipt</Button>
                  <Button variant="secondary" onClick={() => setDialogOpen(true)}>Open dialog</Button>
                </div>
              </div>
            </Surface>
          </div>
        </div>
        <div>
          <div className="vt-toolbar">
            <label className="vt-field">
              Application
              <select aria-label="Application" value={applicationCode} onChange={(event) => setApplicationCode(event.target.value as ApplicationThemeCode)}>
                <option value="commerce">DruChi Commerce</option>
                <option value="academy">DruChi Academy</option>
              </select>
            </label>
            <button type="button" aria-pressed={admin.activeSlot === "a"} onClick={() => setDocument({ ...document, admin: { ...admin, activeSlot: "a" } })}>Configuration A</button>
            <button type="button" aria-pressed={admin.activeSlot === "b"} onClick={() => setDocument({ ...document, admin: { ...admin, activeSlot: "b" } })}>Configuration B</button>
            <button type="button" aria-pressed={admin.mode === "light"} onClick={() => setMode("light")}>Light</button>
            <button type="button" aria-pressed={admin.mode === "dark"} onClick={() => setMode("dark")}>Dark</button>
          </div>
          <label className="vt-field">
            Component override
            <select aria-label="Component override" value={overrideKind} onChange={(event) => setOverrideKind(event.target.value as AdminOverrideKind | "")}>
              <option value="">Application surface</option>
              <option value="card">Card</option>
              <option value="panel">Panel</option>
              <option value="button">Button</option>
              <option value="table">Table</option>
              <option value="form">Form</option>
            </select>
          </label>
          <ColorFieldPage value={page} onChange={(color) => {
            remember();
            updateSlot({ ...slot, pageBackground: { ...slot.pageBackground, [admin.mode]: color } });
          }} />
          <TreatmentInspector
            editor="admin"
            component={overrideKind || "card"}
            treatment={editing}
            presets={approved}
            onGestureStart={remember}
            onChange={changeTreatment}
            onPreset={selectPreset}
            onReset={() => { remember(); selectPreset(slot.presetId); }}
            onResetSection={(section) => {
              const preset = findPreset(slot.presetId);
              if (!preset) return;
              remember();
              changeTreatment({ ...editing, [section]: cloneTreatment(preset.treatment)[section] });
            }}
          >
            {overrideKind ? <button type="button" className="secondary full-width" onClick={() => { remember(); const overrides = { ...slot.overrides }; delete overrides[overrideKind]; updateSlot({ ...slot, overrides }); setNotice("Component override removed."); }}>Remove component override</button> : <p className="vt-hint">Component overrides are limited to card, panel, button, table, and form.</p>}
            <button type="button" className="secondary full-width" disabled={history.length === 0} onClick={() => {
              const previous = history[history.length - 1];
              if (!previous) return;
              setHistory((current) => current.slice(0, -1));
              setDocument(previous);
            }}>Undo</button>
            {history.length === 0 ? <p className="vt-hint">Nothing to undo.</p> : null}
          </TreatmentInspector>
        </div>
      </div>
      </div>
      {dialogOpen && (
        <div className="vt-dialog-layer" onMouseDown={(event) => { if (event.target === event.currentTarget) setDialogOpen(false); }}>
          <div ref={dialogRef} role="dialog" aria-modal="true" aria-labelledby="vt-dialog-title" aria-describedby="vt-dialog-body">
            <Surface
              className="vt-dialog"
              component="dialog"
              treatment={treatmentFor("dialog")}
              mode={admin.mode}
              pageColor={page}
            >
              <h2 id="vt-dialog-title">Record receipt</h2>
              <p id="vt-dialog-body">{inr.format(18500)} from West retail.</p>
              <Button onClick={() => setDialogOpen(false)}>Close</Button>
            </Surface>
          </div>
        </div>
      )}
    </section>
  );
}

function Kpi({ label, value, treatment, mode, page }: { label: string; value: string; treatment: TreatmentDefinition; mode: TreatmentMode; page: string }) {
  return (
    <Surface className="vt-panel" component="card" treatment={treatment} mode={mode} pageColor={page}>
      <span>{label}</span>
      <strong>{value}</strong>
    </Surface>
  );
}

function ColorFieldPage({ value, onChange }: { value: string; onChange: (value: string) => void }) {
  return (
    <label className="color-field">
      Page background
      <div>
        <input type="color" aria-label="Page background" value={value} onChange={(event) => onChange(event.target.value)} />
        <code>{value.toUpperCase()}</code>
      </div>
    </label>
  );
}
