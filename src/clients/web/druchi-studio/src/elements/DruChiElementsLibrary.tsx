import { useEffect, useMemo, useState } from "react";
import {
  Activity, ArrowRight, BadgeCheck, Blocks, BookOpen, Check, ChevronDown,
  ChevronRight, CircleHelp, Code2, Component, Copy, CreditCard, FormInput,
  Grid2X2, Layers3, Menu, MousePointer2, PanelTop, Search, ShieldCheck,
  SlidersHorizontal, Sparkles, Table2, X
} from "lucide-react";
import { Button } from "@eaos/ui";
import { readAdminLayoutPreferences } from "../layout/admin-preferences";
import { resolveRuntimeAppearance, systemPrefersDark } from "../layout/runtime-theme";
import "./druchi-elements-library.css";

type Category = "All components" | "Actions" | "Layout" | "Navigation" | "Forms" | "Data display" | "Feedback";
type ComponentStatus = "Available" | "In progress" | "Planned";
interface LibraryItem {
  id: string; name: string; description: string;
  category: Exclude<Category, "All components">;
  status: ComponentStatus; icon: typeof Component; tags: string[];
}
const categories: Array<{ name: Category; count: number }> = [
  { name: "All components", count: 18 }, { name: "Actions", count: 3 },
  { name: "Layout", count: 4 }, { name: "Navigation", count: 3 },
  { name: "Forms", count: 4 }, { name: "Data display", count: 2 }, { name: "Feedback", count: 2 }
];
const items: LibraryItem[] = [
  { id: "button", name: "Button", description: "Trigger an action or submit a form with clear visual hierarchy.", category: "Actions", status: "Available", icon: MousePointer2, tags: ["action", "interactive", "primary"] },
  { id: "button-group", name: "Button Group", description: "Present related actions together with consistent spacing.", category: "Actions", status: "Planned", icon: Blocks, tags: ["action", "group"] },
  { id: "split-button", name: "Split Button", description: "Combine a primary action with a menu of alternatives.", category: "Actions", status: "Planned", icon: ChevronDown, tags: ["action", "menu"] },
  { id: "card", name: "Card", description: "Group related content into a flexible, scannable surface.", category: "Layout", status: "Planned", icon: PanelTop, tags: ["surface", "container"] },
  { id: "dialog", name: "Dialog", description: "Focus attention on a task with a modal workspace.", category: "Layout", status: "Available", icon: Layers3, tags: ["modal", "overlay"] },
  { id: "accordion", name: "Accordion", description: "Show and hide related content in expandable sections.", category: "Layout", status: "Available", icon: SlidersHorizontal, tags: ["disclosure", "collapsible"] },
  { id: "tabs", name: "Tabs", description: "Switch between related views without leaving the page.", category: "Navigation", status: "Available", icon: Grid2X2, tags: ["navigation", "views"] },
  { id: "dropdown-menu", name: "Dropdown Menu", description: "Reveal a compact list of contextual commands.", category: "Navigation", status: "Available", icon: Menu, tags: ["menu", "actions"] },
  { id: "breadcrumb", name: "Breadcrumb", description: "Show the current location in a navigable hierarchy.", category: "Navigation", status: "Planned", icon: ChevronRight, tags: ["navigation", "hierarchy"] },
  { id: "input", name: "Input", description: "Collect a single line of text with clear labels and states.", category: "Forms", status: "Available", icon: FormInput, tags: ["form", "text"] },
  { id: "select", name: "Select", description: "Choose one value from a list of available options.", category: "Forms", status: "Available", icon: CircleHelp, tags: ["form", "choice"] },
  { id: "checkbox", name: "Checkbox", description: "Select one or more options from a set.", category: "Forms", status: "Available", icon: Check, tags: ["form", "selection"] },
  { id: "switch", name: "Switch", description: "Toggle an immediate on or off setting.", category: "Forms", status: "Available", icon: Activity, tags: ["form", "toggle"] },
  { id: "data-table", name: "Data Table", description: "Organize records with sorting, filtering and selection.", category: "Data display", status: "Available", icon: Table2, tags: ["table", "records"] },
  { id: "stat-card", name: "Stat Card", description: "Surface a key metric with supporting context.", category: "Data display", status: "Planned", icon: CreditCard, tags: ["metric", "dashboard"] },
  { id: "alert", name: "Alert", description: "Communicate important status and contextual information.", category: "Feedback", status: "Planned", icon: CircleHelp, tags: ["status", "message"] },
  { id: "tooltip", name: "Tooltip", description: "Provide concise context on hover or keyboard focus.", category: "Feedback", status: "Available", icon: BookOpen, tags: ["hint", "accessibility"] },
  { id: "progress", name: "Progress", description: "Show completion state for an ongoing task.", category: "Feedback", status: "Planned", icon: ArrowRight, tags: ["status", "loading"] }
];

export default function DruChiElementsLibrary() {
  const [category, setCategory] = useState<Category>("All components");
  const [query, setQuery] = useState("");
  const [selectedId, setSelectedId] = useState("button");
  const [showCode, setShowCode] = useState(false);
  const [darkPreview, setDarkPreview] = useState(false);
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
  const selected = items.find(item => item.id === selectedId) ?? items[0];
  const filtered = useMemo(() => {
    const term = query.trim().toLowerCase();
    return items.filter(item => (category === "All components" || item.category === category) &&
      (!term || [item.name, item.description, item.category, ...item.tags].join(" ").toLowerCase().includes(term)));
  }, [category, query]);

  return <main className={"de-library" + (adminAppearance === "dark" ? " theme-dark" : "")}>
    <header className="de-topbar">
      <div className="de-brand"><div className="de-brand-mark"><Blocks size={19}/></div><div><strong>DruChi <span>Elements</span></strong><small>DESIGN SYSTEM</small></div></div>
      <div className="de-topbar-center"><span>Studio</span><ChevronRight size={14}/><strong>Elements Library</strong></div>
      <div className="de-topbar-actions"><span className="de-version"><i/> v1.0 foundations</span><button className="de-icon-button" type="button" aria-label="Open usage snippet" onClick={() => setShowCode(true)}><BookOpen size={17}/></button><div className="de-avatar" aria-label="Studio workspace">S</div></div>
    </header>
    <div className="de-workspace">
      <aside className="de-sidebar">
        <div className="de-sidebar-label">LIBRARY</div>
        <button className="de-sidebar-link active" type="button" onClick={() => setCategory("All components")}><Grid2X2 size={16}/> Components <span>18</span></button>
        <button className="de-sidebar-link" type="button" onClick={() => setCategory("All components")}><Layers3 size={16}/> Foundations</button>
        <button className="de-sidebar-link" type="button" onClick={() => setCategory("Layout")}><PanelTop size={16}/> Patterns</button>
        <div className="de-sidebar-divider"/><div className="de-sidebar-label">RESOURCES</div>
        <div className="de-resource-card"><div className="de-resource-icon"><Code2 size={16}/></div><strong>Usage guidelines</strong><p>API conventions, accessibility and composition rules.</p><span>Coming soon <ArrowRight size={12}/></span></div>
        <div className="de-sidebar-bottom"><ShieldCheck size={15}/><span>Platform governed library</span></div>
      </aside>
      <section className="de-main">
        <div className="de-page-heading"><div><div className="de-eyebrow"><i/> DESIGN SYSTEM / LIBRARY</div><h1>Elements Library</h1><p>A consistent set of accessible, reusable interface elements for every DruChi application.</p></div><div className="de-heading-actions"><span className="de-coverage"><BadgeCheck size={15}/> {items.filter(item => item.status === "Available").length} available</span><Button variant="outline" size="md" onClick={() => setShowCode(value => !value)}><Code2 size={15}/> {showCode ? "Hide usage" : "View usage"}</Button></div></div>
        <div className="de-summary-strip">
          <div><span className="de-summary-icon blue"><Component size={17}/></span><span><strong>18</strong><small>Components mapped</small></span></div>
          <div><span className="de-summary-icon violet"><Layers3 size={17}/></span><span><strong>7</strong><small>Categories</small></span></div>
          <div><span className="de-summary-icon green"><Check size={17}/></span><span><strong>{items.filter(item => item.status === "Available").length}</strong><small>Ready to use</small></span></div>
          <div className="de-summary-note"><Sparkles size={15}/><span>Built for consistency across EAOS applications</span></div>
        </div>
        <div className="de-catalogue-toolbar"><div><h2>Browse components</h2><p>Select a component to inspect its variants and usage.</p></div><label className="de-search"><Search size={16}/><input value={query} onChange={event => setQuery(event.target.value)} placeholder="Search components..." aria-label="Search components"/></label></div>
        <div className="de-content-grid">
          <div className="de-catalogue">
            <nav className="de-category-list" aria-label="Component categories">{categories.map(item => <button key={item.name} type="button" className={category === item.name ? "selected" : ""} onClick={() => setCategory(item.name)}><span>{item.name}</span><small>{item.count}</small></button>)}</nav>
            <div className="de-component-grid">{filtered.map(item => { const Icon = item.icon; return <button key={item.id} type="button" className={selectedId === item.id ? "de-component-card selected" : "de-component-card"} onClick={() => { setSelectedId(item.id); setShowCode(false); }}><div className="de-component-card-top"><span className="de-component-icon"><Icon size={18}/></span><span className={"de-status " + item.status.toLowerCase().replace(" ", "-")}>{item.status}</span></div><strong>{item.name}</strong><p>{item.description}</p><div className="de-component-card-foot"><span>{item.category}</span><ChevronRight size={15}/></div></button>; })}{filtered.length === 0 && <div className="de-empty"><Search size={22}/><strong>No components found</strong><span>Try another search term or category.</span></div>}</div>
          </div>
          <aside className={"de-inspector " + (darkPreview ? "dark" : "")}>
            <div className="de-inspector-head"><div><span>COMPONENT PREVIEW</span><strong>{selected.name}</strong></div><button type="button" className="de-icon-button" aria-label="Reset preview" onClick={() => setSelectedId("button")}><X size={16}/></button></div>
            <div className="de-preview-toolbar"><span>Live preview</span><div><button type="button" className={darkPreview ? "" : "active"} onClick={() => setDarkPreview(false)}>Light</button><button type="button" className={darkPreview ? "active" : ""} onClick={() => setDarkPreview(true)}>Dark</button></div></div>
            <div className="de-preview-stage"><Preview item={selected}/></div>
            <div className="de-inspector-meta"><span className={"de-status " + selected.status.toLowerCase().replace(" ", "-")}>{selected.status}</span><span>{selected.category}</span></div>
            <p className="de-inspector-description">{selected.description}</p>
            <div className="de-inspector-section"><strong>Variants &amp; states</strong><p>Preview the component in common interaction states.</p>{selected.id === "button" ? <div className="de-variant-list"><Button size="sm">Default</Button><Button size="sm" variant="secondary">Secondary</Button><Button size="sm" variant="outline">Outline</Button><Button size="sm" variant="ghost">Ghost</Button><Button size="sm" disabled>Disabled</Button></div> : <div className="de-variant-placeholder"><SlidersHorizontal size={15}/> Variant matrix will be added as this component is implemented.</div>}</div>
            {showCode && <div className="de-code-panel"><div><Code2 size={14}/><strong>Usage</strong><button type="button" onClick={() => navigator.clipboard?.writeText(usageSnippet(selected))}><Copy size={13}/> Copy</button></div><pre>{usageSnippet(selected)}</pre></div>}
            <div className="de-inspector-footer"><span><ShieldCheck size={14}/> EAOS design tokens</span><span>API reference <ArrowRight size={13}/></span></div>
          </aside>
        </div>
        <footer className="de-page-footer"><span>© DruChi Elements · Governed by EAOS Platform</span><span><i/> All systems operational</span></footer>
      </section>
    </div>
  </main>;
}

function usageSnippet(item: LibraryItem) {
  return item.id === "button" ? '<Button variant="default">Save changes</Button>' : '<' + item.name.replace(/\s/g, "") + ' />';
}

function Preview({ item }: { item: LibraryItem }) {
  const [dialogOpen, setDialogOpen] = useState(false);
  const [tab, setTab] = useState("Overview");
  const [expanded, setExpanded] = useState(true);
  const [checked, setChecked] = useState(true);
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
    default: { const Icon = item.icon; return <div className="de-demo-coming"><span><Icon size={24}/></span><strong>{item.name}</strong><p>This component is mapped in the library and will receive its interactive preview in a later implementation increment.</p></div>; }
  }
}
