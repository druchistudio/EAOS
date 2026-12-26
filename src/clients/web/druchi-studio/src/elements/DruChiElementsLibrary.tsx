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

export default function DruChiElementsLibrary({ initialArea = "components" }: { initialArea?: "components" | "typography" | "foundations" | "patterns" | "guidelines" | "api" } = {}) {
  const [activeArea, setActiveArea] = useState<"components" | "typography" | "foundations" | "patterns" | "guidelines" | "api">(initialArea);
  useEffect(() => { setActiveArea(initialArea); }, [initialArea]);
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

  if (activeArea === "foundations" || activeArea === "patterns" || activeArea === "guidelines" || activeArea === "api") {
    return <LibraryReferenceArea area={activeArea} appearance={adminAppearance} onNavigate={setActiveArea}/>;
  }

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
            <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("foundations")}><Layers3 size={16}/> Foundations</button>
            <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("patterns")}><PanelTop size={16}/> Patterns</button>
            <div className="de-sidebar-divider"/><div className="de-sidebar-label">RESOURCES</div>
            <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("guidelines")}><BookOpen size={16}/> Guidelines</button>
            <button className="de-sidebar-link" type="button" onClick={() => setActiveArea("api")}><Code2 size={16}/> API Reference</button>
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

type LibraryReferenceAreaKey = "foundations" | "patterns" | "guidelines" | "api";

const referenceAreaContent: Record<LibraryReferenceAreaKey, { title: string; eyebrow: string; description: string }> = {
  foundations: { title: "Foundations", eyebrow: "DESIGN SYSTEM / FOUNDATIONS", description: "The verified visual foundations and semantic contracts used across EAOS interface experiences." },
  patterns: { title: "Patterns", eyebrow: "DESIGN SYSTEM / COMPOSITION PATTERNS", description: "Illustrative compositions built from existing public @eaos/ui components. Patterns are examples, not additional component exports." },
  guidelines: { title: "Usage Guidelines", eyebrow: "RESOURCES / GUIDELINES", description: "Practical guidance for composing accessible, responsive and consistent application interfaces." },
  api: { title: "API Reference", eyebrow: "RESOURCES / PUBLIC PACKAGE API", description: "Root exports verified against the current @eaos/ui public entry point and catalogue metadata." }
};

function LibraryReferenceArea({ area, appearance, onNavigate }: { area: LibraryReferenceAreaKey; appearance: "light" | "dark"; onNavigate: (area: "components" | "typography" | LibraryReferenceAreaKey) => void }) {
  const content = referenceAreaContent[area];
  const publicEntries = ELEMENT_CATALOGUE.filter(item => item.readiness === "Public export" && item.exportName);
  return <main className={"de-library" + (appearance === "dark" ? " theme-dark" : "")}>
    <header className="de-topbar">
      <div className="de-brand"><div className="de-brand-mark"><Blocks size={19}/></div><div><strong>DruChi <span>Elements</span></strong><small>DESIGN SYSTEM</small></div></div>
      <div className="de-topbar-center"><span>Studio</span><ChevronRight size={14}/><strong>{content.title}</strong></div>
      <div className="de-topbar-actions"><span className="de-version"><i/> Governed library</span><div className="de-avatar" aria-label="Studio workspace">S</div></div>
    </header>
    <div className="de-workspace">
      <aside className="de-sidebar">
        <div className="de-sidebar-label">LIBRARY</div>
        <button className="de-sidebar-link" type="button" onClick={() => onNavigate("components")}><Grid2X2 size={16}/> Components <span>{ELEMENT_CATALOGUE.length}</span></button>
        <button className="de-sidebar-link" type="button" onClick={() => onNavigate("typography")}><Type size={16}/> Typography</button>
        <button className={"de-sidebar-link" + (area === "foundations" ? " active" : "")} type="button" onClick={() => onNavigate("foundations")}><Layers3 size={16}/> Foundations</button>
        <button className={"de-sidebar-link" + (area === "patterns" ? " active" : "")} type="button" onClick={() => onNavigate("patterns")}><PanelTop size={16}/> Patterns</button>
        <div className="de-sidebar-divider"/><div className="de-sidebar-label">RESOURCES</div>
        <button className={"de-sidebar-link" + (area === "guidelines" ? " active" : "")} type="button" onClick={() => onNavigate("guidelines")}><BookOpen size={16}/> Guidelines</button>
        <button className={"de-sidebar-link" + (area === "api" ? " active" : "")} type="button" onClick={() => onNavigate("api")}><Code2 size={16}/> API Reference</button>
        <div className="de-sidebar-bottom"><ShieldCheck size={15}/><span>Platform governed library</span></div>
      </aside>
      <section className="de-main">
        <div className="de-page-heading"><div><div className="de-eyebrow"><i/> {content.eyebrow}</div><h1 data-typography-role="page-title">{content.title}</h1><p data-typography-role="page-description">{content.description}</p></div></div>
        {area === "foundations" && <div className="de-reference-grid">
          <article className="de-reference-card"><span className="de-reference-kicker">TOKENS · VERIFIED</span><h2 data-typography-role="section-title">Base design tokens</h2><p>Current package defaults exported by @eaos/design-tokens.</p><div className="de-token-row"><span className="de-token-swatch" style={{background:"#2563eb"}}/><span><strong>color.primary</strong><small>#2563eb</small></span></div><div className="de-token-row"><span className="de-token-swatch" style={{background:"#14b8a6"}}/><span><strong>color.accent</strong><small>#14b8a6</small></span></div><div className="de-token-row"><span className="de-token-swatch" style={{background:"#ffffff",border:"1px solid #cbd5e1"}}/><span><strong>color.surface</strong><small>#ffffff</small></span></div><div className="de-token-row"><span className="de-token-swatch" style={{background:"#f5f7fb",border:"1px solid #cbd5e1"}}/><span><strong>color.background</strong><small>#f5f7fb</small></span></div><p className="de-reference-note">Radius defaults: sm 6px · md 12px · lg 16px. These are package defaults, not tenant overrides.</p></article>
          <article className="de-reference-card"><span className="de-reference-kicker">TYPOGRAPHY · VERIFIED</span><h2 data-typography-role="section-title">Semantic typography</h2><p>Use registered semantic roles instead of arbitrary font-size declarations. Application defaults and user overrides are resolved by the shared Typography system.</p><div className="de-role-list">{["app-title","page-title","section-title","body","sidebar-label","form-label","data-table-cell","helper-text"].map(role => <span key={role}><code>{role}</code><small>Registered role</small></span>)}</div><button className="de-reference-action" type="button" onClick={() => onNavigate("typography")}>Open typography preferences <ArrowRight size={14}/></button></article>
          <article className="de-reference-card"><span className="de-reference-kicker">THEMING · VERIFIED</span><h2 data-typography-role="section-title">Theme usage</h2><p>Shared UI exposes ThemeProvider and useTheme. Components should consume semantic theme tokens rather than hard-code application colors.</p><ul><li>Keep light and dark appearance states legible.</li><li>Use semantic color roles for foreground, background, borders and focus.</li><li>Do not treat a visual treatment as a replacement for component semantics.</li></ul></article>
          <article className="de-reference-card"><span className="de-reference-kicker">ICONOGRAPHY · GUIDANCE</span><h2 data-typography-role="section-title">Icon conventions</h2><p>Use consistent Lucide icons with clear meaning and a stable visual size. Decorative icons should not duplicate adjacent accessible names; icon-only controls require an accessible label.</p><span className="de-reference-note">Icon guidance; no independent platform icon-token registry is asserted here.</span></article>
        </div>}
        {area === "patterns" && <div className="de-reference-grid">
          {[{name:"Form field",parts:"FormField · Label · Input · Description · ErrorMessage",desc:"Associate a visible label, control, supporting description and validation feedback."},{name:"Confirmation dialog",parts:"AlertDialog · AlertDialog actions",desc:"Use a confirmation surface for consequential actions and provide a clear cancel path."},{name:"Data review",parts:"DataTable · sorting · filtering · selection",desc:"Present structured records with consistent column semantics and explicit empty/error states."},{name:"Tabbed workspace",parts:"Tabs · TabsList · TabsTrigger · TabsContent",desc:"Group related views while preserving keyboard navigation and clear selected state."}].map(item => <article className="de-reference-card" key={item.name}><span className="de-reference-kicker">COMPOSITION EXAMPLE · ILLUSTRATIVE</span><h2 data-typography-role="section-title">{item.name}</h2><p>{item.desc}</p><div className="de-pattern-parts">{item.parts}</div><span className="de-reference-note">Uses existing exports; not a separately registered public pattern component.</span></article>)}
        </div>}
        {area === "guidelines" && <div className="de-reference-grid">
          {[{title:"Component selection",body:"Prefer an existing public @eaos/ui export. Confirm its documented props and supported behavior before use. Do not infer API support from a visual catalogue concept."},{title:"Forms and validation",body:"Every control needs an accessible name. Keep labels visible, associate descriptions and errors with the field, and do not rely on placeholder text as the label."},{title:"Interaction and keyboard",body:"Use semantic buttons and links, preserve keyboard focus, support Escape where appropriate, and communicate disabled, selected and expanded states."},{title:"Responsive composition",body:"Design for narrow and wide viewports. Avoid fixed widths that force horizontal scrolling; verify layouts at mobile, tablet and desktop sizes."},{title:"Theme and typography",body:"Use semantic theme tokens and registered EAOS typography roles. Do not add arbitrary font-size declarations or bypass the Typography provider."},{title:"Accessibility",body:"Use correct landmarks and heading order, meaningful accessible names, sufficient contrast and visible focus. Automated scans complement—not replace—manual assistive-technology review."}].map(item => <article className="de-reference-card" key={item.title}><span className="de-reference-kicker">PRACTICE</span><h2 data-typography-role="section-title">{item.title}</h2><p>{item.body}</p></article>)}
        </div>}
        {area === "api" && <div className="de-api-summary"><div className="de-api-summary-count"><strong>{publicEntries.length}</strong><span>Verified component exports in catalogue</span></div><p>Names below are drawn from the Elements catalogue, whose root export names are checked against <code>src/shared/frontend/ui/src/index.ts</code>. This view documents component exports only; it does not claim to be a generated TypeScript declaration browser.</p><div className="de-api-list">{publicEntries.map(item => <article key={item.id}><div><strong>{item.exportName}</strong><span>{item.category}</span></div><code>import {"{"} {item.exportName} {"}"} from "@eaos/ui";</code><p>{item.description}</p>{item.familyExports.length > 0 && <small>Family exports: {item.familyExports.join(", ")}</small>}<button type="button" onClick={() => onNavigate("components")}>View catalogue <ArrowRight size={13}/></button></article>)}</div></div>}
        <footer className="de-page-footer"><span>© DruChi Elements · Governed by EAOS Platform</span><span><i/> {content.title}</span></footer>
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
