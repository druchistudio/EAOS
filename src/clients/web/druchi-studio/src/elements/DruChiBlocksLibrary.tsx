import { useCallback, useEffect, useMemo, useState } from "react";
import {
  ArrowLeft, Blocks, Box, ChevronDown, Code2, Component, Factory, FileText, Grid2X2,
  Layers3, List, Maximize2, Minimize2, Minus, Monitor, Plus, Search, ShieldCheck, Smartphone, Tablet
} from "lucide-react";
import { Button, Typography } from "@eaos/ui";
import {
  createPlatformCatalogueClient,
  type AdminAssetSummary,
  type AdminVersionDto,
  type PlatformCatalogueClient
} from "@eaos/ui/admin-experience";
import { smpAccessToken } from "../auth/SmpSignIn";
import { StudioElementRenderer } from "./StudioElementRenderer";
import "./druchi-blocks-library.css";

type Viewport = "desktop" | "tablet" | "mobile";
type InspectorTab = "preview" | "details" | "versions" | "dependencies";
type LifecycleFilter = "All Blocks" | "Published" | "Drafts";

interface ResolvedChild {
  readonly slotId: string;
  readonly order: number;
  readonly assetId: string;
  readonly versionId: string;
  readonly exportId: string | null;
  readonly elementName: string | null;
  readonly properties: Record<string, unknown>;
  readonly unresolved: string | null;
}

interface CatalogueBlock {
  readonly assetKey: string;
  readonly name: string;
  readonly description: string;
  readonly industry: string;
  readonly status: string;
  readonly version: string;
  readonly versionId: string | null;
  readonly checksum: string | null;
  readonly published: boolean;
  readonly document: Record<string, unknown> | null;
  readonly children: readonly ResolvedChild[];
  readonly documentError: string | null;
}

function useCatalogueClient(): PlatformCatalogueClient | null {
  return useMemo(() => {
    const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL?.trim();
    return baseUrl ? createPlatformCatalogueClient({
      baseUrl,
      headers: (): Record<string, string> => {
        const token = smpAccessToken();
        return token ? { Authorization: `Bearer ${token}` } : {};
      }
    }) : null;
  }, []);
}

function recordOf(value: unknown): Record<string, unknown> {
  return value && typeof value === "object" && !Array.isArray(value) ? value as Record<string, unknown> : {};
}

function textOf(value: unknown): string {
  return typeof value === "string" ? value : "";
}

function selectedVersion(item: AdminAssetSummary): AdminVersionDto | null {
  return item.latestPublished ?? item.openDraft ?? null;
}

async function loadDocument(client: PlatformCatalogueClient, item: AdminAssetSummary, version: AdminVersionDto): Promise<Record<string, unknown>> {
  if (version.status === "Published" || version.status === "Deprecated" || version.status === "Retired") {
    const loaded = await client.getDocument(version.versionId);
    return loaded.value.document;
  }
  const loaded = await client.getVersion("blocks", item.assetKey, version.versionId);
  return recordOf(loaded.value.document);
}

async function resolveChildren(
  client: PlatformCatalogueClient,
  document: Record<string, unknown>,
  elementCache: Map<string, Record<string, unknown>>
): Promise<ResolvedChild[]> {
  const children = Array.isArray(document.children) ? document.children : [];
  const resolved: ResolvedChild[] = [];
  for (const entry of children) {
    const child = recordOf(entry);
    const pin = recordOf(child.element);
    const assetId = textOf(pin.assetId);
    const versionId = textOf(pin.versionId);
    const defaults = recordOf(child.propertyDefaults);
    if (!assetId || !versionId) {
      resolved.push({
        slotId: textOf(child.slotId) || "unknown",
        order: typeof child.order === "number" ? child.order : resolved.length,
        assetId, versionId, exportId: null, elementName: null, properties: defaults,
        unresolved: "This child does not pin an exact Element assetId and versionId."
      });
      continue;
    }
    try {
      if (!elementCache.has(versionId)) {
        const loaded = await client.getDocument(versionId);
        elementCache.set(versionId, loaded.value.document);
      }
      const elementDocument = elementCache.get(versionId) ?? {};
      const display = recordOf(elementDocument.display);
      resolved.push({
        slotId: textOf(child.slotId) || "unknown",
        order: typeof child.order === "number" ? child.order : resolved.length,
        assetId,
        versionId,
        exportId: textOf(elementDocument.exportId) || null,
        elementName: textOf(display.name) || null,
        properties: defaults,
        unresolved: textOf(elementDocument.exportId) ? null : "The pinned Element version did not resolve to a registered export."
      });
    } catch {
      resolved.push({
        slotId: textOf(child.slotId) || "unknown",
        order: typeof child.order === "number" ? child.order : resolved.length,
        assetId, versionId, exportId: null, elementName: null, properties: defaults,
        unresolved: "The pinned Element version could not be loaded from the SMP catalogue."
      });
    }
  }
  return resolved.sort((left, right) => left.order - right.order);
}

export default function DruChiBlocksLibrary({ onManageCatalogue }: { onManageCatalogue?: () => void } = {}) {
  const client = useCatalogueClient();
  const [industry, setIndustry] = useState("All Industries");
  const [lifecycle, setLifecycle] = useState<LifecycleFilter>("All Blocks");
  const [query, setQuery] = useState("");
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const [viewport, setViewport] = useState<Viewport>("desktop");
  const [tab, setTab] = useState<InspectorTab>("preview");
  const [workspacePreview, setWorkspacePreview] = useState(false);
  const [zoom, setZoom] = useState(100);
  const [items, setItems] = useState<CatalogueBlock[]>([]);
  const [loading, setLoading] = useState(true);
  const [problem, setProblem] = useState<string | null>(null);
  const [reuseMessage, setReuseMessage] = useState("");

  const load = useCallback(async () => {
    if (!client) {
      setProblem("Set VITE_SAAS_MANAGEMENT_API_URL to the SaaS Management API address to read the governed Block catalogue.");
      setItems([]);
      setLoading(false);
      return;
    }
    setLoading(true);
    try {
      const summaries = await client.listAssets("blocks");
      const elementCache = new Map<string, Record<string, unknown>>();
      const loaded: CatalogueBlock[] = [];
      for (const summary of summaries) {
        const version = selectedVersion(summary);
        let document: Record<string, unknown> | null = null;
        let documentError: string | null = null;
        let children: ResolvedChild[] = [];
        if (version?.versionId) {
          try {
            document = await loadDocument(client, summary, version);
            children = await resolveChildren(client, document, elementCache);
          } catch (reason) {
            documentError = reason instanceof Error ? reason.message : "The Block document could not be loaded from SMP.";
          }
        } else {
          documentError = "This Block has no readable catalogue version.";
        }
        const display = recordOf(document?.display);
        loaded.push({
          assetKey: summary.assetKey,
          name: summary.name,
          description: summary.description,
          industry: textOf(display.category) || "Unclassified",
          status: version?.status ?? "Unavailable",
          version: version?.version ?? "",
          versionId: version?.versionId ?? null,
          checksum: version?.checksum ?? null,
          published: Boolean(summary.latestPublished),
          document,
          children,
          documentError
        });
      }
      setItems(loaded);
      setSelectedKey(current => current && loaded.some(item => item.assetKey === current) ? current : loaded[0]?.assetKey ?? null);
      setProblem(null);
    } catch (reason) {
      setItems([]);
      setProblem(reason instanceof Error ? reason.message : "The SMP Block catalogue is unavailable.");
    } finally {
      setLoading(false);
    }
  }, [client]);

  useEffect(() => { void load(); }, [load]);

  const industries = useMemo(() => ["All Industries", ...[...new Set(items.map(item => item.industry))].sort((left, right) => left.localeCompare(right))], [items]);
  const filtered = useMemo(() => {
    const term = query.trim().toLowerCase();
    return items.filter(item =>
      (industry === "All Industries" || item.industry === industry) &&
      (lifecycle === "All Blocks" || (lifecycle === "Published" ? item.published : !item.published)) &&
      (!term || [item.name, item.description, item.industry, item.assetKey, item.status, item.version].join(" ").toLowerCase().includes(term))
    );
  }, [items, industry, lifecycle, query]);
  const selected = items.find(item => item.assetKey === selectedKey) ?? filtered[0] ?? null;

  function selectBlock(item: CatalogueBlock) {
    setSelectedKey(item.assetKey);
    setTab("preview");
    setReuseMessage("");
  }

  async function reusePublished(item: CatalogueBlock) {
    if (!item.published || !item.versionId) return;
    const payload = `${item.assetKey} ${item.version} ${item.versionId}`;
    try {
      await navigator.clipboard.writeText(item.versionId);
      setReuseMessage(`Published Block ${payload} is ready to reuse. The immutable version id was copied.`);
    } catch {
      setReuseMessage(`Published Block ${payload} is ready to reuse.`);
    }
  }

  return (
    <main className="db-library">
      <header className="db-topbar">
        <a data-typography-role="app-title" className="db-brand" href="/admin" aria-label="EAOS Studio home">
          <span className="db-brand-mark"><Blocks size={22}/></span>
          <span><strong data-typography-role="app-title">EAOS</strong><small data-typography-role="caption">ENTERPRISE APPLICATION OPERATING SYSTEM</small></span>
        </a>
        <div className="db-product" data-typography-role="app-title"><span className="db-product-mark"><Blocks size={17}/></span><strong>DruChi Studio</strong><ChevronDown size={14}/></div>
        <div className="db-top-actions"><Search size={18}/><span className="db-notification">●</span><span className="db-avatar">S</span><Typography variant="body-small">Studio workspace</Typography></div>
      </header>

      <div className="db-shell">
        <aside className="db-sidebar">
          <a data-typography-role="sidebar-label" className="db-side-link" href="/admin"><ArrowLeft size={17}/> Home</a>
          <div className="db-side-group"><div className="db-side-heading" data-typography-role="sidebar-group-title"><Blocks size={17}/> Studio Library <ChevronDown size={14}/></div>
            <a data-typography-role="sidebar-label" className="db-side-link" href="/admin/components"><Component size={17}/> Elements</a>
            <a data-typography-role="sidebar-label" className="db-side-link active" href="/admin/blocks" aria-current="page"><Box size={17}/> Blocks</a>
            <span data-typography-role="sidebar-label" className="db-side-link planned"><Layers3 size={17}/> Sections <small>Next</small></span>
            <span className="db-side-link planned"><FileText size={17}/> Page Templates <small>Next</small></span>
            <span className="db-side-link planned"><Grid2X2 size={17}/> Website Templates <small>Next</small></span>
          </div>
          <div className="db-side-divider"/>
          <a data-typography-role="sidebar-label" className="db-side-link" href="/admin/components"><ShieldCheck size={17}/> Foundations</a>
          <a data-typography-role="sidebar-label" className="db-side-link" href="/admin/components"><Grid2X2 size={17}/> Patterns</a>
          <a data-typography-role="sidebar-label" className="db-side-link" href="/admin/components"><FileText size={17}/> Guidelines</a>
          <a className="db-side-link" href="/admin/components"><Code2 size={17}/> API Reference</a>
          <div className="db-side-divider"/>
          <div data-typography-role="sidebar-description" className="db-side-bottom"><ShieldCheck size={16}/><span>Platform-governed library</span></div>
        </aside>

        <section className="db-main">
          <div className="db-heading-row">
            <div className="db-heading-copy">
              <div className="db-eyebrow"><i/> STUDIO LIBRARY / COMPOSITION</div>
              <div className="db-title-line"><span className="db-title-icon"><Box size={30}/></span><div><Typography variant="page-title" as="h1">Blocks Library</Typography><Typography variant="page-description" as="p">Reusable content compositions built with Elements. Records are read from the SMP catalogue.</Typography></div></div>
            </div>
            {onManageCatalogue ? <Button type="button" variant="outline" onClick={onManageCatalogue}>Inspect catalogue data</Button> : null}
          </div>

          <div className="db-tabs" data-typography-role="tab-label" role="tablist" aria-label="Block lifecycle filters">
            {(["All Blocks", "Published", "Drafts"] as const).map(label => (
              <button type="button" role="tab" aria-selected={lifecycle === label} className={lifecycle === label ? "active" : ""} key={label} onClick={() => setLifecycle(label)}>{label}</button>
            ))}
          </div>

          <div className="db-toolbar">
            <label className="db-filter"><Typography variant="form-label" as="span">Industry</Typography><span className="db-select-wrap"><Factory size={15}/><select data-typography-role="form-value" aria-label="Filter by industry" value={industry} onChange={event => setIndustry(event.target.value)}>{industries.map(item => <option key={item}>{item}</option>)}</select><ChevronDown size={14}/></span></label>
            <label className="db-search"><Search size={16}/><input data-typography-role="form-value" data-typography-placeholder="form-placeholder" aria-label="Search blocks" value={query} onChange={event => setQuery(event.target.value)} placeholder="Search blocks..."/></label>
            <div className="db-view-toggle" aria-label="Catalogue view"><button type="button" className="active" aria-label="Grid view"><Grid2X2 size={17}/></button><button type="button" aria-label="List view" disabled><List size={17}/></button></div>
          </div>

          {problem ? <p className="db-empty" role="alert">{problem}</p> : null}

          <div className={"db-content" + (workspacePreview ? " workspace-preview" : "")}>
            <section className="db-catalogue" aria-label="Block catalogue">
              <div className="db-results-line"><Typography variant="body-small">{loading ? "Loading catalogue Blocks…" : `${filtered.length} catalogue Block${filtered.length === 1 ? "" : "s"}`}</Typography><Typography variant="caption">Select a card to inspect its published composition</Typography></div>
              <div className="db-card-grid">
                {filtered.map(item => (
                  <article tabIndex={0} key={item.assetKey} aria-label={item.name} aria-current={selected?.assetKey === item.assetKey ? "true" : undefined} className={"db-block-card" + (selected?.assetKey === item.assetKey ? " selected" : "")} onClick={() => selectBlock(item)} onKeyDown={event => { if (event.key === "Enter" || event.key === " ") { event.preventDefault(); selectBlock(item); } }}>
                    <BlockArtwork item={item}/>
                    <div className="db-card-copy">
                      <div className="db-card-title"><Typography variant="card-title">{item.name}</Typography><span data-typography-role="badge-label" className="db-industry-chip">{industryCode(item.industry)}</span></div>
                      <Typography variant="body-small">{item.description}</Typography>
                      <div className="db-card-tags" data-typography-role="badge-label"><span data-typography-role="badge-label">{item.industry}</span><span data-typography-role="badge-label">{item.assetKey}</span></div>
                      <div className="db-card-foot" data-typography-role="caption"><Typography variant="caption">{item.status}{item.version ? ` · ${item.version}` : ""}</Typography><span className={item.published ? "db-published-status" : "db-sample-status"}>{item.published ? "Published" : "Draft"}</span></div>
                    </div>
                  </article>
                ))}
                {!loading && filtered.length === 0 && <div className="db-empty"><Search size={24}/><Typography variant="card-title">No matching Blocks</Typography><Typography variant="body-small">{items.length ? "Change the industry, lifecycle or search terms." : "No Block assets are available from the SMP catalogue."}</Typography></div>}
              </div>
            </section>

            <aside className="db-inspector" aria-label="Block inspector">
              {!selected ? <div className="db-inspector-panel"><Typography variant="section-title" as="h2">No Block selected</Typography><Typography variant="body-small">Catalogue records appear here after SMP returns Block assets.</Typography></div> : <>
                {!workspacePreview && <div className="db-inspector-tabs" data-typography-role="tab-label" role="tablist" aria-label="Block inspector tabs">
                  {(["preview", "details", "versions", "dependencies"] as const).map(value => <button type="button" role="tab" aria-selected={tab === value} className={tab === value ? "active" : ""} key={value} onClick={() => setTab(value)}>{value[0]!.toUpperCase()+value.slice(1)}</button>)}
                </div>}
                {tab === "preview" && <>
                  <div className="db-preview-toolbar"><div className="db-preview-mode"><Typography variant="body-small">Preview:</Typography><Typography variant="caption">{selected.name}</Typography></div><div className="db-preview-tools"><div className="db-device-toggle" data-typography-role="button-label" aria-label="Preview viewport">{(["desktop", "tablet", "mobile"] as const).map(value => <button type="button" aria-label={value+" preview"} aria-pressed={viewport === value} className={viewport === value ? "active" : ""} key={value} onClick={() => setViewport(value)}>{value === "desktop" ? <Monitor size={16}/> : value === "tablet" ? <Tablet size={16}/> : <Smartphone size={16}/>}</button>)}</div><div className="db-zoom-controls" aria-label="Preview zoom controls"><button type="button" aria-label="Zoom out" title="Zoom out" disabled={zoom <= 50} onClick={() => setZoom(value => Math.max(50, value - 10))}><Minus size={15}/></button><span aria-live="polite">{zoom}%</span><button type="button" aria-label="Zoom in" title="Zoom in" disabled={zoom >= 150} onClick={() => setZoom(value => Math.min(150, value + 10))}><Plus size={15}/></button><button type="button" aria-label="Reset zoom" title="Reset zoom" onClick={() => setZoom(100)}>100%</button></div><button type="button" className="db-workspace-toggle" onClick={() => setWorkspacePreview(value => !value)}>{workspacePreview ? <Minimize2 size={15}/> : <Maximize2 size={15}/>} {workspacePreview ? "Exit Workspace Preview" : "Workspace Preview"}</button></div></div>
                  <div className={"db-preview-scroll "+(viewport === "mobile" ? "mobile" : viewport === "tablet" ? "tablet" : "desktop")} style={{ zoom: zoom / 100 }}>
                    <div className="db-preview-page block-only">
                      <CompositionPreview item={selected}/>
                    </div>
                  </div>
                </>}
                {!workspacePreview && tab === "details" && <InspectorDetails item={selected} reuseMessage={reuseMessage} onReuse={() => void reusePublished(selected)}/>}
                {!workspacePreview && tab === "versions" && <InspectorVersions item={selected}/>}
                {!workspacePreview && tab === "dependencies" && <InspectorDependencies item={selected}/>}
              </>}
            </aside>
          </div>

          <footer className="db-footer"><span><ShieldCheck size={14}/> Catalogue records are read from SMP. Published versions stay immutable.</span><span>Blocks Library</span></footer>
        </section>
      </div>
    </main>
  );
}

function industryCode(industry: string) {
  if (industry === "Manufacturing") return "MFG";
  if (industry === "Retail & Grocery") return "RTL";
  if (industry === "Education") return "EDU";
  if (industry === "Hospitality") return "HSP";
  if (industry === "Healthcare") return "HLT";
  if (industry === "Real Estate") return "RES";
  return industry.slice(0, 3).toUpperCase() || "BLK";
}

function BlockArtwork({ item }: { item: CatalogueBlock }) {
  const child = item.children[0];
  return <div className="db-artwork db-artwork-composition">
    <div className="db-artwork-badge">{industryCode(item.industry)}</div>
    {child && !child.unresolved && child.exportId
      ? <StudioElementRenderer element={{ instanceId: `${item.assetKey}-card`, exportId: child.exportId, properties: child.properties }} />
      : <Typography variant="caption">{item.documentError ?? child?.unresolved ?? "Composition preview unavailable"}</Typography>}
  </div>;
}

function CompositionPreview({ item }: { item: CatalogueBlock }) {
  if (item.documentError) return <div className="db-composition-preview" role="alert"><Typography variant="body-small">{item.documentError}</Typography></div>;
  if (!item.document) return <div className="db-composition-preview"><Typography variant="body-small">The Block document is not available.</Typography></div>;
  const layout = recordOf(item.document.layout);
  return <section className="db-composition-preview" aria-label={`${item.name} composition preview`}>
    <Typography variant="caption">{textOf(layout.kind) || "stack"} · {textOf(layout.gapToken) || "space"}</Typography>
    {item.children.length === 0 ? <Typography variant="body-small">This Block document has no child placements.</Typography> : item.children.map(child => (
      <div key={`${child.slotId}-${child.order}`} className="db-composition-child">
        <Typography variant="caption">{child.slotId} · {child.elementName ?? "Element"} · {child.versionId}</Typography>
        {child.unresolved || !child.exportId
          ? <div role="alert" data-studio-element-error="unresolved-dependency">{child.unresolved ?? "Unsupported or unresolved Element."}</div>
          : <StudioElementRenderer element={{ instanceId: `${item.assetKey}-${child.order}`, exportId: child.exportId, properties: child.properties }} />}
      </div>
    ))}
  </section>;
}

function InspectorDetails({ item, reuseMessage, onReuse }: { item: CatalogueBlock; reuseMessage: string; onReuse: () => void }) {
  return <div className="db-inspector-panel"><Typography variant="section-title" as="h2">{item.name}</Typography><Typography variant="body-small">{item.description}</Typography><dl><dt>Asset key</dt><dd>{item.assetKey}</dd><dt>Industry</dt><dd>{item.industry}</dd><dt>Lifecycle</dt><dd>{item.status}</dd><dt>Version</dt><dd>{item.version || "None"}</dd><dt>Version id</dt><dd>{item.versionId ?? "None"}</dd><dt>Checksum</dt><dd>{item.checksum ?? "None"}</dd></dl>{item.published ? <Button type="button" onClick={onReuse}>Reuse published Block</Button> : <Typography variant="body-small">Only published Blocks can be reused.</Typography>}{reuseMessage ? <Typography variant="body-small" role="status">{reuseMessage}</Typography> : null}</div>;
}

function InspectorVersions({ item }: { item: CatalogueBlock }) {
  return <div className="db-inspector-panel"><Typography variant="section-title" as="h2">Version history</Typography><Typography variant="body-small">{item.version ? `${item.version} · ${item.status}` : "No readable version."}</Typography><Typography variant="caption">{item.versionId}</Typography></div>;
}

function InspectorDependencies({ item }: { item: CatalogueBlock }) {
  return <div className="db-inspector-panel"><Typography variant="section-title" as="h2">Composition dependencies</Typography>{item.children.length === 0 ? <Typography variant="body-small">No pinned Element references were loaded.</Typography> : <dl>{item.children.map(child => <div key={`${child.slotId}-${child.versionId}`}><dt>{child.elementName ?? child.exportId ?? "Unresolved Element"}</dt><dd>{child.assetId} · {child.versionId}{child.unresolved ? ` · ${child.unresolved}` : ""}</dd></div>)}</dl>}</div>;
}
