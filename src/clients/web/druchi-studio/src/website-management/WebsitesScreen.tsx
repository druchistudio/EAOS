import { useState } from "react";
import { Globe2, Plus, RefreshCw } from "lucide-react";
import { Button } from "@eaos/ui";
import { studioHostConfig } from "../platform/eaosHostConfig";
import { createStudioWebsiteApi, type StudioPage, type StudioWebsite } from "./studioWebsiteApi";

export function WebsitesScreen() {
  const host = studioHostConfig();
  const [instanceId, setInstanceId] = useState("");
  const [applicationCode, setApplicationCode] = useState("druchi-commerce");
  const [websiteId, setWebsiteId] = useState("");
  const [name, setName] = useState("");
  const [primaryHost, setPrimaryHost] = useState("");
  const [pageTitle, setPageTitle] = useState("");
  const [pageSlug, setPageSlug] = useState("");
  const [website, setWebsite] = useState<StudioWebsite | null>(null);
  const [websites, setWebsites] = useState<StudioWebsite[]>([]);
  const [pages, setPages] = useState<StudioPage[]>([]);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const scope = { instanceId: instanceId.trim(), applicationCode: applicationCode.trim() };
  const ready = !!host.baseUrl && !!scope.instanceId && !!scope.applicationCode;
  const api = host.baseUrl ? createStudioWebsiteApi(host.baseUrl) : null;

  async function run(action: () => Promise<void>) {
    setBusy(true); setMessage("");
    try { await action(); }
    catch (error) { setMessage(error instanceof Error ? error.message : "The Studio request failed."); }
    finally { setBusy(false); }
  }
  async function loadWebsites() {
    if (!api || !ready) return;
    await run(async () => {
      const result = await api.listWebsites(scope);
      setWebsites(result.items);
      setMessage(`${result.items.length} website(s) loaded for this application instance.`);
    });
  }
  async function loadWebsite(id = websiteId) {
    if (!api || !ready || !id.trim()) return;
    await run(async () => {
      const record = await api.getWebsite(scope, id.trim());
      const result = await api.listPages(scope, record.id);
      setWebsite(record); setWebsiteId(record.id); setPages(result.items);
      setWebsites(current => current.some(item => item.id === record.id) ? current : [record, ...current]);
      setMessage("Website loaded from its tenant application database.");
    });
  }
  async function createWebsite() {
    if (!api || !ready || !name.trim() || !primaryHost.trim()) return;
    await run(async () => {
      const record = await api.createWebsite(scope, { name: name.trim(), primaryHost: primaryHost.trim() });
      setWebsite(record); setWebsiteId(record.id); setPages([]);
      setWebsites(current => [record, ...current.filter(item => item.id !== record.id)]);
      setMessage("Website created in the tenant application database.");
    });
  }
  async function createPage() {
    if (!api || !website || !pageTitle.trim() || !pageSlug.trim()) return;
    await run(async () => {
      await api.createPage(scope, website.id, { title: pageTitle.trim(), slug: pageSlug.trim(), parentPageId: null, sortOrder: pages.length });
      const result = await api.listPages(scope, website.id);
      setPages(result.items); setPageTitle(""); setPageSlug("");
      setMessage("Page created.");
    });
  }

  return <div>
    <div className="page-heading"><div><div className="eyebrow">DRUCHI STUDIO · TENANT CONTENT</div><h1>Websites</h1><p>Manage tenant websites and their page structure. Design and content editing are separate workflows.</p></div></div>
    {!host.baseUrl && <div className="website-message">EAOS.Host URL is not configured. Set VITE_EAOS_HOST_URL before using website management.</div>}
    <section className="panel website-form">
      <div className="panel-head"><div><h3>Tenant application scope</h3><p>EAOS.Host resolves the tenant database from this application instance. No database name or connection string is accepted from the browser.</p></div></div>
      <div className="website-context">
        <label>Application instance ID<input value={instanceId} onChange={e=>setInstanceId(e.target.value)} placeholder="Application instance ID" /></label>
        <label>Application code<input value={applicationCode} onChange={e=>setApplicationCode(e.target.value)} placeholder="druchi-commerce" /></label>
        <label>Website ID<input value={websiteId} onChange={e=>setWebsiteId(e.target.value)} placeholder="Existing website GUID" /></label>
      </div>
      <div className="website-actions">
        <Button type="button" variant="outline" disabled={!ready || busy} onClick={()=>void loadWebsites()}><RefreshCw size={15}/> Refresh websites</Button>
        <Button type="button" variant="outline" disabled={!ready || !websiteId.trim() || busy} onClick={()=>void loadWebsite()}><Globe2 size={15}/> Load by ID</Button>
      </div>
    </section>
    <section className="panel website-form" style={{marginTop:16}}>
      <div className="panel-head"><div><h3>Websites in this application instance</h3><p>Select a website to manage its pages.</p></div></div>
      {websites.length === 0 ? <p className="empty">Refresh to load existing websites, or create the first website below.</p> : websites.map(item=><div className="website-record" key={item.id}><div><strong>{item.name}</strong><div>{item.primaryHost}</div><small>{item.id}</small></div><button type="button" disabled={busy} onClick={()=>void loadWebsite(item.id)}>{website?.id === item.id ? "Selected" : "Open website"}</button></div>)}
    </section>
    <section className="panel website-form" style={{marginTop:16}}>
      <div className="panel-head"><div><h3>Create website</h3><p>Creates a website record in the selected tenant database.</p></div><Globe2 size={20}/></div>
      <div className="website-context">
        <label>Website name<input value={name} onChange={e=>setName(e.target.value)} placeholder="DruChi Commerce Website"/></label>
        <label>Primary host<input value={primaryHost} onChange={e=>setPrimaryHost(e.target.value)} placeholder="www.example.com"/></label>
      </div>
      <div><Button type="button" disabled={!ready || !name.trim() || !primaryHost.trim() || busy} onClick={()=>void createWebsite()}><Plus size={15}/> Create website</Button></div>
    </section>
    {website && <section className="panel website-form" style={{marginTop:16}}>
      <div className="panel-head"><div><h3>{website.name}</h3><p>{website.primaryHost} · {website.id}</p></div><span className="scope-pill">Tenant website</span></div>
      <div className="section-title"><h2>Pages</h2><p>Page records are managed here; section composition and publishing are separate next steps.</p></div>
      <div className="website-context">
        <label>Page title<input value={pageTitle} onChange={e=>setPageTitle(e.target.value)} placeholder="Home"/></label>
        <label>Page slug<input value={pageSlug} onChange={e=>setPageSlug(e.target.value)} placeholder="home"/></label>
      </div>
      <div><Button type="button" disabled={!pageTitle.trim() || !pageSlug.trim() || busy} onClick={()=>void createPage()}><Plus size={15}/> Add page</Button></div>
      {pages.length === 0 ? <p className="empty">No pages have been created for this website.</p> : pages.map(page=><div className="website-record" key={page.id}><div><strong>{page.title}</strong><div><code>/{page.slug}</code> · {page.status}</div></div><small>{page.id}</small></div>)}
    </section>}
    {message && <p className="website-message" role="status">{message}</p>}
    {busy && <p role="status">Working…</p>}
  </div>;
}
