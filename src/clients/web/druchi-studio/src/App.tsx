import { useEffect, useState } from "react";
import { isRequestCancelled } from "@eaos/api-client";
import {
  Activity, Bell, Blocks, Check, ChevronDown, CircleHelp, Database,
  FileCog, LayoutDashboard, Palette, Search, Settings2, ShieldCheck,
  SlidersHorizontal, WandSparkles, PanelLeftClose, PanelLeft, Save
} from "lucide-react";
import { AppConfigurationScreen } from "./app-configuration/AppConfigurationScreen";
import ButtonPreview from "./elements/ButtonPreview";
import DataTablePreview from "./elements/DataTablePreview";
import FormsPreview from "./elements/FormsPreview";
import { createStudioAppConfigurationApi, type AppConfigurationRecord } from "./services/appConfigurationApi";

type Section = "Overview" | "App Configuration" | "Theme Designer" | "Components";

const themeKey = "eaos.studio.themeTokens.prototype.v1";
const defaultTokens = { primary: "#2563eb", accent: "#14b8a6", surface: "#ffffff", background: "#f5f7fb", radius: "12", font: "Inter" };

function readTokens() {
  try { const raw = localStorage.getItem(themeKey); return raw ? JSON.parse(raw) : defaultTokens; }
  catch { return defaultTokens; }
}

export default function App() {
  const [section, setSection] = useState<Section>("Overview");
  const [tokens, setTokens] = useState(readTokens);
  const [collapsed, setCollapsed] = useState(false);
  const [saved, setSaved] = useState(false);

  useEffect(() => { localStorage.removeItem("eaos.studio.appConfiguration.prototype.v1"); }, []);
  useEffect(() => { localStorage.setItem(themeKey, JSON.stringify(tokens)); }, [tokens]);

  function flashSaved() { setSaved(true); window.setTimeout(() => setSaved(false), 1800); }

  return <div className="app-shell">
    <aside className={`sidebar ${collapsed ? "collapsed" : ""}`}>
      <div className="brand"><div className="brand-mark">D</div>{!collapsed && <div><strong>DruChi</strong><span>STUDIO</span></div>}</div>
      <div className="workspace-switch"><div className="workspace-icon">E</div>{!collapsed && <><div className="workspace-copy"><strong>EAOS Workspace</strong><span>Development</span></div><ChevronDown size={15}/></>}</div>
      <div className="nav-label">{!collapsed && "WORKSPACE"}</div>
      <nav>
        <button className={section === "Overview" ? "active" : ""} onClick={() => setSection("Overview")}><LayoutDashboard size={18}/>{!collapsed && "Overview"}</button>
        <button className={section === "App Configuration" ? "active" : ""} onClick={() => setSection("App Configuration")}><SlidersHorizontal size={18}/>{!collapsed && "App Configuration"}</button>
        <button className={section === "Theme Designer" ? "active" : ""} onClick={() => setSection("Theme Designer")}><Palette size={18}/>{!collapsed && "Theme Designer"}</button>
      </nav>
      <div className="nav-label lower">{!collapsed && "PLATFORM"}</div>
      <nav>
        <button className={section === "Components" ? "active" : ""} onClick={() => setSection("Components")}><Blocks size={18}/>{!collapsed && "Components"}</button>
        <button onClick={() => setSection("Overview")}><Database size={18}/>{!collapsed && "Data Models"}</button>
        <button onClick={() => setSection("Overview")}><ShieldCheck size={18}/>{!collapsed && "Access Control"}</button>
      </nav>
      <div className="sidebar-bottom">
        <button><CircleHelp size={18}/>{!collapsed && "Help & Documentation"}</button>
        <div className="profile"><div className="avatar">EA</div>{!collapsed && <div><strong>EAOS Admin</strong><span>Workspace owner</span></div>}</div>
      </div>
    </aside>

    <main className="main">
      <header className="topbar">
        <button className="icon-btn" onClick={() => setCollapsed(!collapsed)} title="Toggle sidebar">{collapsed ? <PanelLeft size={18}/> : <PanelLeftClose size={18}/>}</button>
        <div className="breadcrumbs"><span>EAOS</span><b>/</b><strong>{section}</strong></div>
        <div className="top-actions"><div className="search-global"><Search size={15}/><span>Search anything</span><kbd>⌘ K</kbd></div><button className="icon-btn"><Bell size={18}/></button><div className="top-avatar">EA</div></div>
      </header>

      <div className="content">
        {section === "Overview" && <Overview setSection={setSection}/>}
        {section === "App Configuration" && <AppConfigurationScreen/>}
        {section === "Theme Designer" && <ThemeDesigner tokens={tokens} setTokens={setTokens} onSave={flashSaved}/>}
        {section === "Components" && <><ButtonPreview/><DataTablePreview/><FormsPreview/></>}
      </div>
      <footer><span>EAOS Platform Preview <i/> Development workspace</span><span>{saved ? <b className="saved"><Check size={13}/> Saved</b> : "Theme tokens are stored in this browser"}</span></footer>
    </main>
  </div>;
}

function PageHeading({eyebrow, title, description, action}: {eyebrow:string;title:string;description:string;action?:React.ReactNode}) {
  return <div className="page-heading"><div><div className="eyebrow">{eyebrow}</div><h1>{title}</h1><p>{description}</p></div>{action}</div>;
}
function Overview({setSection}:{setSection:(s:Section)=>void}) {
  const [items, setItems] = useState<AppConfigurationRecord[]>([]);
  const [totalCount, setTotalCount] = useState<number | null>(null);
  const [unavailable, setUnavailable] = useState(false);
  useEffect(() => {
    const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL;
    if (!baseUrl?.trim()) { setUnavailable(true); return; }
    const controller = new AbortController();
    const api = createStudioAppConfigurationApi(baseUrl);
    api.getConfigurations({ page: 1, pageSize: 4, status: "All", signal: controller.signal })
      .then(response => { setItems(response.body.items); setTotalCount(response.body.totalCount); setUnavailable(false); })
      .catch(error => { if (!controller.signal.aborted && !isRequestCancelled(error)) setUnavailable(true); });
    return () => controller.abort();
  }, []);
  return <>
    <PageHeading eyebrow="WORKSPACE OVERVIEW" title="Good morning, Admin" description="Your EAOS development workspace at a glance." action={<button className="primary" onClick={() => setSection("App Configuration")}><Settings2 size={16}/> Manage settings</button>}/>
    <div className="welcome-card"><div><div className="welcome-tag"><WandSparkles size={14}/> EAOS PLATFORM</div><h2>Build your enterprise workspace.</h2><p>Configure platform behavior, define design tokens and shape the experience delivered to every application.</p><button className="welcome-button" onClick={() => setSection("Theme Designer")}>Open Theme Designer <span>→</span></button></div><div className="welcome-art"><div className="art-window"><div className="art-bar"><i/><i/><i/></div><div className="art-lines"><b/><b/><b/><b/></div><div className="art-circles"><i/><i/><i/></div></div><div className="art-float"><Palette size={22}/></div></div></div>
    <div className="section-title"><div><h2>Workspace at a glance</h2><p>Current configuration and platform status</p></div></div>
    <div className="stat-grid">
      <Stat icon={<FileCog/>} label="Configuration keys" value={totalCount === null ? "…" : String(totalCount)} detail={unavailable ? "SaaS Management API unavailable" : "Platform configuration"}/>
      <Stat icon={<Palette/>} label="Theme tokens" value="6" detail="Active design values"/>
      <Stat icon={<Blocks/>} label="Platform modules" value="3" detail="Initial workspace areas"/>
      <Stat icon={<Activity/>} label="Environment" value="Development" detail="Local preview"/>
    </div>
    <div className="two-col">
      <div className="panel"><div className="panel-head"><div><h3>Recent configuration</h3><p>Platform settings from SaaS Management</p></div><button className="text-action" onClick={() => setSection("App Configuration")}>View all →</button></div>{items.map(x=><div className="recent-row" key={x.id}><div className="recent-icon"><Settings2 size={16}/></div><div className="recent-copy"><strong>{x.label}</strong><span>{x.key}</span></div><span className="scope-pill">{x.scopeType}</span></div>)}{items.length === 0 && <p className="empty">{unavailable ? "Configuration could not be loaded." : "No platform configuration has been created yet."}</p>}</div>
      <div className="panel"><div className="panel-head"><div><h3>Development progress</h3><p>Initial working increment</p></div><span className="status-dot">Active</span></div><div className="progress-item"><div><span>Studio application shell</span><b>Ready</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div><div className="progress-item"><div><span>Configuration editor</span><b>Connected</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div><div className="progress-item"><div><span>Theme designer</span><b>Prototype</b></div><div className="progress-track"><i style={{width:"72%"}}/></div></div><div className="progress-item"><div><span>Server persistence</span><b>Connected</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div></div>
    </div>
  </>;
}
function Stat({icon,label,value,detail}:{icon:React.ReactNode;label:string;value:string;detail:string}) { return <div className="stat-card"><div className="stat-icon">{icon}</div><span>{label}</span><strong>{value}</strong><small>{detail}</small></div>; }

function ThemeDesigner({tokens,setTokens,onSave}:{tokens:typeof defaultTokens;setTokens:(v:typeof defaultTokens)=>void;onSave:()=>void}) {
  const update=(k:keyof typeof defaultTokens,v:string)=>setTokens({...tokens,[k]:v});
  return <>
    <PageHeading eyebrow="DESIGN SYSTEM" title="Theme Designer" description="Customize the visual identity and preview your design tokens live." action={<button className="primary" onClick={onSave}><Save size={16}/> Save theme</button>}/>
    <div className="theme-layout"><div className="panel token-panel"><div className="panel-head"><div><h3>Brand tokens</h3><p>Core colors and shape settings</p></div><span className="status-dot">Live preview</span></div>
      <ColorField label="Primary color" value={tokens.primary} onChange={v=>update("primary",v)}/><ColorField label="Accent color" value={tokens.accent} onChange={v=>update("accent",v)}/><ColorField label="Surface color" value={tokens.surface} onChange={v=>update("surface",v)}/><ColorField label="Page background" value={tokens.background} onChange={v=>update("background",v)}/>
      <div className="field-row"><label>Corner radius <b>{tokens.radius}px</b></label><input type="range" min="4" max="24" value={tokens.radius} onChange={e=>update("radius",e.target.value)}/></div><div className="field-row"><label>Font family</label><select value={tokens.font} onChange={e=>update("font",e.target.value)}><option>Inter</option><option>Roboto</option><option>System UI</option></select></div>
      <button className="secondary full-width" onClick={()=>setTokens(defaultTokens)}>Reset to defaults</button>
    </div><div className="panel preview-panel"><div className="panel-head"><div><h3>Application preview</h3><p>Preview of shared DruChi Elements tokens</p></div><span className="preview-label">PREVIEW</span></div><div className="preview-app" style={{background:tokens.background,fontFamily:tokens.font}}><div className="preview-top"><div className="preview-logo" style={{background:tokens.primary}}>D</div><strong>DruChi Commerce</strong><span>Workspace</span><div className="preview-user">AK</div></div><div className="preview-body"><div className="preview-side"><i/><i/><i/><i/></div><div className="preview-main"><div className="preview-title">Welcome back</div><div className="preview-sub">Your business overview</div><div className="preview-cards"><div/><div/><div/></div><div className="preview-chart"><div/><div/><div/><div/><div/><div/><div/></div><button style={{background:tokens.primary,borderRadius:Number(tokens.radius)}}>Create new</button><button className="preview-outline" style={{borderColor:tokens.accent,color:tokens.accent,borderRadius:Number(tokens.radius)}}>View reports</button></div></div></div></div></div>
  </>;
}
function ColorField({label,value,onChange}:{label:string;value:string;onChange:(v:string)=>void}) {return <div className="color-field"><label>{label}</label><div><input type="color" value={value} onChange={e=>onChange(e.target.value)}/><code>{value.toUpperCase()}</code></div></div>;}
