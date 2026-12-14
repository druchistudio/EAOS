import { useEffect, useRef, useState } from "react";
import { Button, DataTable, Input, Select } from "@eaos/ui";
import { Surface, useAppliedComponent } from "@eaos/ui/treatment";

const rows = [
  { id: "sample-north", label: "Sample north", note: "Representative row" },
  { id: "sample-south", label: "Sample south", note: "Representative row" }
];

export function ThemeWorkspace() {
  const panel = useAppliedComponent("panel");
  const dialogTreatment = useAppliedComponent("dialog");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [notesOpen, setNotesOpen] = useState(false);
  const [sampleName, setSampleName] = useState("North sample");
  const [channel, setChannel] = useState("counter");
  const dialogRef = useRef<HTMLDivElement>(null);
  const pageRef = useRef<HTMLDivElement>(null);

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
      ? [...root.querySelectorAll<HTMLElement>("button, [href], input, select, textarea")].filter((item) => !item.hasAttribute("disabled"))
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

  const mode = panel?.mode ?? dialogTreatment?.mode ?? "light";
  const page = panel?.page ?? dialogTreatment?.page;

  return (
    <div className="theme-workspace" ref={pageRef}>
      <section className="panel">
        <h2>Representative workspace</h2>
        <p>These controls show the application theme. Catalogue, inventory, purchase, POS, and payments are not implemented.</p>
        <div className="workspace-grid">
          {panel ? (
            <Surface className="card" component="card" treatment={panel.treatment} mode={mode} pageColor={page}>
              <h2>Open items</h2>
              <p>No invoices. Invoicing is not implemented.</p>
            </Surface>
          ) : (
            <article className="card">
              <h2>Open items</h2>
              <p>No invoices. Invoicing is not implemented.</p>
            </article>
          )}
          <form className="panel" onSubmit={(event) => event.preventDefault()}>
            <h2>Sample entry</h2>
            <label>Name<Input aria-label="Sample name" value={sampleName} onValueChange={setSampleName} /></label>
            <label>Channel
              <Select aria-label="Sample channel" value={channel} onValueChange={setChannel}>
                <option value="counter">Counter</option>
                <option value="desk">Desk</option>
              </Select>
            </label>
            <div className="actions">
              <Button variant="success">Save sample</Button>
              <Button variant="secondary" type="button" onClick={() => setDialogOpen(true)}>Open dialog</Button>
              <Button variant="outline" type="button" onClick={() => setNotesOpen((open) => !open)}>{notesOpen ? "Close notes" : "Open notes"}</Button>
            </div>
          </form>
        </div>
        <DataTable
          label="Representative rows"
          data={rows}
          getRowId={(row) => row.id}
          columns={[
            { id: "label", header: "Label", accessor: (row) => row.label },
            { id: "note", header: "Note", accessor: (row) => row.note }
          ]}
        />
      </section>
      {notesOpen ? (
        <aside className="app-drawer" aria-label="Notes">
          <h2>Notes</h2>
          <p>This drawer is part of the application shell. It does not store business records.</p>
        </aside>
      ) : null}
      {dialogOpen ? (
        <div className="app-dialog-layer" onMouseDown={(event) => { if (event.target === event.currentTarget) setDialogOpen(false); }}>
          <div ref={dialogRef} role="dialog" aria-modal="true" aria-labelledby="app-dialog-title">
            {dialogTreatment ? (
              <Surface className="app-dialog" component="dialog" treatment={dialogTreatment.treatment} mode={dialogTreatment.mode} pageColor={dialogTreatment.page}>
                <h2 id="app-dialog-title">Sample dialog</h2>
                <p>This dialog confirms the application theme. It does not record a transaction.</p>
                <Button onClick={() => setDialogOpen(false)}>Close</Button>
              </Surface>
            ) : (
              <div className="app-dialog">
                <h2 id="app-dialog-title">Sample dialog</h2>
                <p>This dialog confirms the application theme. It does not record a transaction.</p>
                <Button onClick={() => setDialogOpen(false)}>Close</Button>
              </div>
            )}
          </div>
        </div>
      ) : null}
    </div>
  );
}
