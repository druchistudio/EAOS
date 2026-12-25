import { useEffect, useMemo, useState } from "react";
import {
  ArrowRight, BadgeCheck, Blocks, BookOpen, Check, ChevronDown,
  ChevronRight, Code2, Component, Copy, Grid2X2, Layers3, PanelTop,
  Search, ShieldCheck, Sparkles, Type, X, Maximize2, Minimize2
} from "lucide-react";
import { Button, TypographySettings } from "@eaos/ui";
import {
  ELEMENT_CATALOGUE, ELEMENT_CATEGORIES,
  type CatalogueReadiness, type ElementCategory
} from "./catalogue/element-catalogue";
import PackageBackedPreview from "./previews/PackageBackedPreview";
import { readAdminLayoutPreferences } from "../layout/admin-preferences";
import { resolveRuntimeAppearance, systemPrefersDark } from "../layout/runtime-theme";
import "./druchi-elements-library.css";

type Category = "All components" | ElementCategory;

const categories = [
  { name: "All components" as const, count: ELEMENT_CATALOGUE.length },
  ...ELEMENT_CATEGORIES.map(name => ({
    name,
    count: ELEMENT_CATALOGUE.filter(item => item.category === name).length
  }))
];
const items = ELEMENT_CATALOGUE;

function readinessClass(readiness: CatalogueReadiness) {
  return readiness === "Public export" ? "public-export" :
    readiness === "Pattern candidate" ? "pattern-candidate" : "planned-concept";
}

export default function DruChiElementsLibrary() {
  const [activeArea, setActiveArea] = useState<"components" | "typography">("components");
  const [category, setCategory] = useState<Category>("All components");
  const [query, setQuery] = useState("");
  const [selectedId, setSelectedId] = useState("button");
  const [showCode, setShowCode] = useState(false);
  const [darkPreview, setDarkPreview] = useState(false);
  const [workspacePreview, setWorkspacePreview] = useState(false);
  const [adminAppearance, setAdminAppearance] = useState<"light" | "dark">(() => {
    const preferences = readAdminLayoutPreferences();
    return resolveRuntimeAppearance(preferences.appearanceMode, systemPrefersDark());
  });

  useEffect(() => {
    const syncAppearance = () => {
      const preferences = readAdminLayoutPreferences();
      setAdminAppearance(resolveRuntimeAppearance(preferences.appearanceMode, systemPrefersDark()));
    };
    syncAppearance();
    window.addEventListener("storage", syncAppearance);
    window.addEventListener("eaos:admin-appearance-change", syncAppearance);
    return () => {
      window.removeEventListener("storage", syncAppearance);
      window.removeEventListener("eaos:admin-appearance-change", syncAppearance);
    };
  }, []);
  const selected = items.find(item => item.id === selectedId) ?? items[0]!;
  const filtered = useMemo(() => {
    const term = query.trim().toLowerCase();
    return items.filter(item => (category === "All components" || item.category === category) &&
      (!term || [item.name, item.description, item.category, item.readiness, item.exportName ?? "", item.previewFidelity, ...item.tags].join(" ").toLowerCase().includes(term)));
  }, [category, query]);

  if (activeArea === "typography") {
    return <main className={"de-library" + (adminAppearance === "dark" ? " theme-dark" : "")}>
        <header className="de-topbar">
          <div className="de-brand"><div className="de-brand-mark"><Blocks size={19}/></div><div><strong>DruChi <span>Elements</span></strong><small>DESIGN SYSTEM</small></div></div>
          <div className="de-topbar-center"><span>Studio</span><ChevronRight size={14}/><strong>Typography preferences</strong></div>
          <div className="de-topbar-actions"><span className="de-version"><i/> Semantic typography</span></div>
        </header>
        <div className="de-workspace">
          <aside className="de-sidebar">
            <div className="de-sidebar-label">LIBRARY</div>
            <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("components")}><Grid2X2 size={16}/> Components <span>{items.length}</span></button>
            <button className="de-sidebar-link active" type="button" aria-current="page"><Type size={16}/> Typography</button>
            <div className="de-sidebar-bottom"><ShieldCheck size={15}/><span>Platform governed library</span></div>
          </aside>
          <section className="de-main">
            <div className="de-page-heading"><div><div className="de-eyebrow"><i/> DESIGN SYSTEM / FOUNDATIONS</div><h1 data-typography-role="page-title">Typography preferences</h1><p data-typography-role="page-description">Customize the size of every semantic text role. Application defaults are retained when a role is not customized.</p></div></div>
            <div className="de-content-grid"><div className="de-catalogue" style={{gridColumn:"1 / -1"}}><TypographySettings title="Semantic typography" description="Adjust individual role sizes in rem. Values are constrained to 0.6rem–3rem and saved for this DruChi Studio browser profile unless account settings are connected."/></div></div>
            <footer className="de-page-footer"><span>© DruChi Elements · Governed by EAOS Platform</span><span><i/> Typography settings</span></footer>
          </section>
        </div>
      </main>;
  }

  return <main className={"de-library" + (adminAppearance === "dark" ? " theme-dark" : "")}>
    <header className="de-topbar">
      <div className="de-brand"><div className="de-brand-mark"><Blocks size={19}/></div><div><strong>DruChi <span>Elements</span></strong><small>DESIGN SYSTEM</small></div></div>
      <div className="de-topbar-center"><span>Studio</span><ChevronRight size={14}/><strong>Elements Library</strong></div>
      <div className="de-topbar-actions"><span className="de-version"><i/> v1.0 foundations</span><button className="de-icon-button" type="button" aria-label="Open usage snippet" onClick={() => setShowCode(true)}><BookOpen size={17}/></button><div className="de-avatar" aria-label="Studio workspace">S</div></div>
    </header>
    <div className="de-workspace">
      <aside className="de-sidebar">
        <div className="de-sidebar-label">LIBRARY</div>
        <button className="de-sidebar-link active" type="button" onClick={() => setCategory("All components")}><Grid2X2 size={16}/> Components <span>{items.length}</span></button>
        <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("typography")}><Type size={16}/> Typography</button>
        <button className="de-sidebar-link" type="button" onClick={() => setCategory("All components")}><Layers3 size={16}/> Foundations</button>
        <button className="de-sidebar-link" type="button" onClick={() => setCategory("Layout & surfaces")}><PanelTop size={16}/> Patterns</button>
        <div className="de-sidebar-divider"/><div className="de-sidebar-label">RESOURCES</div>
        <div className="de-resource-card"><div className="de-resource-icon"><Code2 size={16}/></div><strong>Usage guidelines</strong><p>API conventions, accessibility and composition rules.</p><span>Coming soon <ArrowRight size={12}/></span></div>
        <div className="de-sidebar-bottom"><ShieldCheck size={15}/><span>Platform governed library</span></div>
      </aside>
      <section className="de-main">
        <div className="de-page-heading"><div><div className="de-eyebrow"><i/> DESIGN SYSTEM / LIBRARY</div><h1 data-typography-role="page-title">Elements Library</h1><p data-typography-role="page-description">A consistent set of accessible, reusable interface elements for every DruChi application.</p></div><div className="de-heading-actions"><span className="de-coverage"><BadgeCheck size={15}/> {ELEMENT_CATALOGUE.filter(item => item.readiness === "Public export").length} public exports</span><Button variant="outline" size="md" onClick={() => setShowCode(value => !value)}><Code2 size={15}/> {showCode ? "Hide usage" : "View usage"}</Button></div></div>
        <div className="de-summary-strip">
          <div><span className="de-summary-icon blue"><Component size={17}/></span><span><strong>{items.length}</strong><small>Catalogue entries</small></span></div>
          <div><span className="de-summary-icon violet"><Layers3 size={17}/></span><span><strong>{ELEMENT_CATEGORIES.length}</strong><small>Categories</small></span></div>
          <div><span className="de-summary-icon green"><Check size={17}/></span><span><strong>{ELEMENT_CATALOGUE.filter(item => item.readiness === "Public export").length}</strong><small>Public exports</small></span></div>
          <div className="de-summary-note"><Sparkles size={15}/><span>Built for consistency across EAOS applications</span></div>
        </div>
        <div className="de-catalogue-toolbar"><div><h2 data-typography-role="section-title">Browse components</h2><p data-typography-role="section-description">Select a component to inspect its variants and usage.</p></div><label className="de-search"><Search size={16}/><input value={query} onChange={event => setQuery(event.target.value)} placeholder="Search components..." aria-label="Search components"/></label></div>
        <div className="de-content-grid">
          <div className="de-catalogue">
            <nav className="de-category-list" aria-label="Component categories">{categories.map(item => <button key={item.name} type="button" className={category === item.name ? "selected" : ""} onClick={() => setCategory(item.name)}><span>{item.name}</span><small>{item.count}</small></button>)}</nav>
            <div className="de-component-grid">{filtered.map(item => { const Icon = item.icon; return <button key={item.id} type="button" className={selectedId === item.id ? "de-component-card selected" : "de-component-card"} onClick={() => { setSelectedId(item.id); setShowCode(false); }}><div className="de-component-card-top"><span className="de-component-icon"><Icon size={18}/></span><span className={"de-status " + readinessClass(item.readiness)}>{item.readiness}</span></div><strong data-typography-role="card-title">{item.name}</strong><p data-typography-role="body-small">{item.description}</p><div className="de-component-card-foot"><span>{item.category}</span><ChevronRight size={15}/></div></button>; })}{filtered.length === 0 && <div className="de-empty"><Search size={22}/><strong data-typography-role="empty-state-title">No components found</strong><span data-typography-role="empty-state-description">Try another search term or category.</span></div>}</div>
          </div>
          <aside className={"de-inspector " + (darkPreview ? "dark " : "") + (workspacePreview ? "workspace-preview" : "")}>
            <div className="de-inspector-head"><div><span>COMPONENT PREVIEW</span><strong>{selected.name}</strong></div><div className="de-inspector-head-actions"><button type="button" className="de-icon-button" aria-label={workspacePreview ? "Exit Workspace Preview" : "Workspace Preview"} title={workspacePreview ? "Exit Workspace Preview" : "Workspace Preview"} onClick={() => setWorkspacePreview(value => !value)}>{workspacePreview ? <Minimize2 size={16}/> : <Maximize2 size={16}/>}</button><button type="button" className="de-icon-button" aria-label="Reset preview" onClick={() => setSelectedId("button")}><X size={16}/></button></div></div>
            <div className="de-preview-toolbar"><span>{selected.previewFidelity}</span><div><button type="button" className={darkPreview ? "" : "active"} onClick={() => setDarkPreview(false)}>Light</button><button type="button" className={darkPreview ? "active" : ""} onClick={() => setDarkPreview(true)}>Dark</button></div></div>
            <div className="de-preview-stage"><div className="de-preview-component"><Preview item={selected} dark={darkPreview}/></div></div>
            <div className="de-inspector-meta"><span className={"de-status " + readinessClass(selected.readiness)}>{selected.readiness}</span><span>{selected.category}</span><span>{selected.previewFidelity}</span></div>
            <p className="de-inspector-description">{selected.description}</p>
            <div className="de-inspector-section"><strong>Catalogue metadata</strong><p>{selected.exportName ? `@eaos/ui export: ${selected.exportName}` : "No matching @eaos/ui root component export."}</p>{selected.familyExports.length > 0 && <p>Family exports: {selected.familyExports.join(", ")}</p>}<p>Content schema: {selected.contentEditor.contentSchemaRef ?? "Not registered"}</p><p>Tenant content editing: {selected.contentEditor.tenantEditable}</p></div>
            <div className="de-inspector-section"><strong>Variants &amp; states</strong><p>Preview fidelity is tracked separately from component export availability.</p>{selected.id === "button" ? <div className="de-variant-list"><Button size="sm">Default</Button><Button size="sm" variant="secondary">Secondary</Button><Button size="sm" variant="outline">Outline</Button><Button size="sm" variant="ghost">Ghost</Button><Button size="sm" disabled>Disabled</Button></div> : <div className="de-variant-placeholder">Variant matrix is not yet verified for this catalogue entry.</div>}</div>
            {showCode && <div className="de-code-panel"><div><Code2 size={14}/><strong>Usage</strong><button type="button" onClick={() => navigator.clipboard?.writeText(usageSnippet(selected))}><Copy size={13}/> Copy</button></div><pre>{usageSnippet(selected)}</pre></div>}
            <div className="de-inspector-footer"><span><ShieldCheck size={14}/> EAOS design tokens</span><span>API reference <ArrowRight size={13}/></span></div>
          </aside>
        </div>
        <footer className="de-page-footer"><span>© DruChi Elements · Governed by EAOS Platform</span><span><i/> All systems operational</span></footer>
      </section>
    </div>
  </main>;
}

function usageSnippet(item: (typeof ELEMENT_CATALOGUE)[number]) {
  if (!item.exportName) return "No public @eaos/ui component export is registered for this catalogue entry.";
  return `import { ${item.exportName} } from "@eaos/ui";\n\n<${item.exportName} />`;
}

function Preview({ item, dark = false }: { item: (typeof ELEMENT_CATALOGUE)[number]; dark?: boolean }) {
  const [dialogOpen, setDialogOpen] = useState(false);
  const [tab, setTab] = useState("Overview");
  const [expanded, setExpanded] = useState(true);
  const [checked, setChecked] = useState(true);
  if (["input", "select", "checkbox", "switch", "textarea", "radio-group", "slider", "date-picker", "label", "description", "required-indicator", "error-message", "dialog", "alert-dialog", "tabs", "accordion", "dropdown-menu", "tooltip", "data-table", "lookup", "file-upload", "time-picker", "date-range-picker", "form-field", "form", "field-group", "field-array", "form-section", "form-wizard"].includes(item.id)) {
    return <PackageBackedPreview itemId={item.id} appearance={dark ? "dark" : "light"} />;
  }
  switch (item.id) {
    case "button": return <div className="de-demo-stack"><Button>Primary action</Button><Button variant="outline">Secondary</Button><Button variant="ghost">Ghost action</Button></div>;
    case "dialog": return <div className="de-demo-stack"><div className="de-mini-dialog"><div className="de-mini-dialog-bar"/><strong>Confirm changes</strong><p>Review your changes before continuing.</p><div><Button size="sm" variant="outline">Cancel</Button><Button size="sm" onClick={() => setDialogOpen(true)}>Continue</Button></div></div>{dialogOpen && <div className="de-demo-toast" role="status">Dialog interaction preview <button onClick={() => setDialogOpen(false)} type="button">Dismiss</button></div>}</div>;
    case "tabs": return <div className="de-demo-tabs"><div>{["Overview", "Activity", "Settings"].map(name => <button type="button" className={tab === name ? "active" : ""} onClick={() => setTab(name)} key={name}>{name}</button>)}</div><strong>{tab}</strong><p>{tab === "Overview" ? "A concise summary of your workspace." : tab === "Activity" ? "Recent changes and events appear here." : "Configure preferences for this view."}</p></div>;
    case "accordion": return <div className="de-demo-accordion"><button type="button" onClick={() => setExpanded(value => !value)}><strong>What is DruChi Elements?</strong><ChevronDown size={16}/></button>{expanded && <p>A governed library of reusable interface components for EAOS applications.</p>}</div>;
    case "checkbox": return <label className="de-demo-check"><input type="checkbox" checked={checked} onChange={event => setChecked(event.target.checked)}/> Enable notifications</label>;
    case "input": return <label className="de-demo-input">Workspace name<input defaultValue="DruChi Commerce"/></label>;
    case "select": return <label className="de-demo-input">Select a plan<select defaultValue="growth"><option value="starter">Starter</option><option value="growth">Growth</option><option value="enterprise">Enterprise</option></select></label>;
    case "switch": return <label className="de-demo-check"><input type="checkbox" checked={checked} onChange={event => setChecked(event.target.checked)}/> {checked ? "Enabled" : "Disabled"}</label>;
    case "data-table": return <div className="de-demo-table"><div><strong>Product</strong><strong>Stock</strong><strong>Status</strong></div><div><span>Notebook A5</span><span>124</span><em>In stock</em></div><div><span>Pen blue</span><span>58</span><em>In stock</em></div><div><span>Marker set</span><span>0</span><em className="low">Out of stock</em></div></div>;
    case "card": return <div className="de-demo-card"><span>MONTHLY REVENUE</span><strong>₹ 2,48,500</strong><small>↑ 12.8% from last month</small></div>;
    default: { const Icon = item.icon; return <div className="de-demo-coming"><span><Icon size={24}/></span><strong>{item.name}</strong><p>No dedicated preview is registered yet. This placeholder does not demonstrate the exported component API.</p></div>; }
  }
}
