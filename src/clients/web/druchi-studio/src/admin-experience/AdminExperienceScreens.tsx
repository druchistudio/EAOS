import { useCallback, useEffect, useMemo, useState } from "react";
import { Button, DataTable, Input, Select, Switch, Textarea, getElementAdapter } from "@eaos/ui";
import {
  AdminExperienceError,
  createPlatformCatalogueClient,
  type AdminApplicationPolicy,
  type AdminAssetDetail,
  type AdminAssetRef,
  type AdminAssetSegment,
  type AdminAssetSummary,
  type AdminAuditEntry,
  type AdminFieldError,
  type AdminValidationReport,
  type AdminVersionDto,
  type PlatformCatalogueClient,
  type PolicyInput
} from "@eaos/ui/admin-experience";
import { smpAccessToken } from "../auth/SmpSignIn";

export type AdminExperienceSection = "Admin Templates" | "Admin Themes" | "Visual Treatments" | "Element Catalogue" | "Block Catalogue" | "Section Catalogue" | "Page Template Catalogue" | "Website Template Catalogue" | "Publication" | "Application Defaults" | "Admin Audit";

const segmentOf: Record<"Admin Templates" | "Admin Themes" | "Visual Treatments" | "Element Catalogue" | "Block Catalogue" | "Section Catalogue" | "Page Template Catalogue" | "Website Template Catalogue", { segment: AdminAssetSegment; type: "AdminTemplate" | "Theme" | "VisualTreatment" | "Element" | "Block" | "Section" | "PageTemplate" | "WebsiteTemplate"; singular: string; starter: string }> = {
  "Admin Templates": { segment: "admin-templates", type: "AdminTemplate", singular: "template", starter: JSON.stringify({ schemaVersion: 1, layoutTemplateId: "classic-sidebar" }, null, 2) },
  "Admin Themes": { segment: "themes", type: "Theme", singular: "theme", starter: "{\n  \n}" },
  "Visual Treatments": { segment: "treatments", type: "VisualTreatment", singular: "visual treatment", starter: "{\n  \n}" },
  "Element Catalogue": { segment: "elements", type: "Element", singular: "element", starter: JSON.stringify({ schemaVersion: 1, exportId: "eaos.ui.Button", display: { name: "Button", category: "Actions", description: "Triggers an approved user action." }, compatibility: { uiPackage: "@eaos/ui", runtimeMin: "1.0.0", runtimeMaxMajor: 1 }, properties: { type: "object", additionalProperties: false, properties: { content: { type: "string", minLength: 1, maxLength: 120 }, variant: { type: "string", enum: ["default", "secondary", "outline", "ghost", "success", "danger", "info"] }, size: { type: "string", enum: ["sm", "md", "lg"] }, disabled: { type: "boolean" }, type: { type: "string", enum: ["button", "submit", "reset"] } }, required: ["content"] }, slots: [] }, null, 2) },
  "Block Catalogue": { segment: "blocks", type: "Block", singular: "block", starter: JSON.stringify({ schemaVersion: 1, display: { name: "New Block", category: "Content", description: "Reusable governed content composition." }, layout: { kind: "stack", gapToken: "space-3", responsive: { small: "stack", medium: "stack", large: "stack" } }, slots: [{ id: "content", allowedChildTypes: ["Element", "Block"], minItems: 0, maxItems: 64 }], children: [] }, null, 2) },
  "Section Catalogue": { segment: "sections" as AdminAssetSegment, type: "Section", singular: "section", starter: JSON.stringify({ schemaVersion: 1, display: { name: "New Section", category: "Content", description: "Reusable website section." }, blocks: [] }, null, 2) },
  "Page Template Catalogue": { segment: "page-templates" as AdminAssetSegment, type: "PageTemplate", singular: "page template", starter: JSON.stringify({ schemaVersion: 1, display: { name: "New Page Template", category: "Pages", description: "Reusable page composition." }, sections: [] }, null, 2) },
  "Website Template Catalogue": { segment: "website-templates" as AdminAssetSegment, type: "WebsiteTemplate", singular: "website template", starter: JSON.stringify({ schemaVersion: 1, display: { name: "New Website Template", category: "Industry", description: "Reusable multi-page website composition." }, pages: [] }, null, 2) }
};

type CatalogueAssetReference = { readonly assetType: string; readonly assetKey: string; readonly versionId: string };

const segmentForType = (type: string): AdminAssetSegment => type === "AdminTemplate" ? "admin-templates" : type === "Theme" ? "themes" : type === "VisualTreatment" ? "treatments" : type === "Element" ? "elements" : type === "Section" ? "sections" as AdminAssetSegment : type === "PageTemplate" ? "page-templates" as AdminAssetSegment : type === "WebsiteTemplate" ? "website-templates" as AdminAssetSegment : "blocks";

/** The platform catalogue lives on the SaaS Management API. Identity is decided by the server. */
function useCatalogueClient(): PlatformCatalogueClient | null {
  return useMemo(() => {
    const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL?.trim();
    return baseUrl ? createPlatformCatalogueClient({ baseUrl, headers: (): Record<string, string> => { const token = smpAccessToken(); return token ? { Authorization: `Bearer ${token}` } : {}; } }) : null;
  }, []);
}

interface Problem {
  readonly title: string;
  readonly detail: string;
  readonly errors: readonly AdminFieldError[];
}

function toProblem(reason: unknown): Problem {
  if (reason instanceof AdminExperienceError)
    return { title: reason.problem.title, detail: reason.status === 412 ? "Someone else changed this. Reload and try again." : reason.problem.detail, errors: reason.problem.errors };
  return { title: "Request failed", detail: reason instanceof Error ? reason.message : "The platform catalogue is unavailable.", errors: [] };
}

function ProblemNotice({ problem }: { problem: Problem | null }) {
  if (!problem) return null;
  return (
    <div role="alert" className="panel">
      <strong>{problem.title}</strong>
      {problem.detail ? <p>{problem.detail}</p> : null}
      {problem.errors.length > 0 ? <ul>{problem.errors.map((error, index) => <li key={`${error.field}-${index}`}><code>{error.field}</code> {error.message}</li>)}</ul> : null}
    </div>
  );
}

function Heading({ eyebrow, title, description }: { eyebrow: string; title: string; description: string }) {
  return <div className="page-heading"><div><div className="eyebrow">{eyebrow}</div><h1>{title}</h1><p>{description}</p></div></div>;
}

function formatTime(value?: string | null): string {
  return value ? new Date(value).toLocaleString() : "";
}

export function AdminExperienceScreen({ section, surface = "smp" }: { section: AdminExperienceSection; surface?: "smp" | "studio-library" }) {
  const client = useCatalogueClient();
  if (!client)
    return <Heading eyebrow="ADMIN EXPERIENCE" title={section} description="Set VITE_SAAS_MANAGEMENT_API_URL to the SaaS Management API address to manage the Admin Experience catalogue." />;
  if (section === "Publication") return <PublicationQueue client={client} />;
  if (section === "Application Defaults") return <ApplicationDefaults client={client} />;
  if (section === "Admin Audit") return <AuditHistory client={client} />;
  return <AssetCatalogue client={client} section={section} surface={surface} />;
}

type VisualAssetType = "Element" | "Block" | "Section" | "PageTemplate" | "WebsiteTemplate";
type VisualDocument = Record<string, unknown>;

function recordOf(value: unknown): Record<string, unknown> {
  return value && typeof value === "object" && !Array.isArray(value) ? value as Record<string, unknown> : {};
}

function stringsOf(value: unknown): string[] {
  if (typeof value === "string" && value.trim()) return [value.trim()];
  if (Array.isArray(value)) return value.filter((item): item is string => typeof item === "string" && Boolean(item.trim())).map(item => item.trim());
  return [];
}

function documentOf(item: AdminAssetSummary): VisualDocument | null {
  return item.latestPublished?.document ?? item.openDraft?.document ?? null;
}

function industryLabels(document: VisualDocument | null, type?: VisualAssetType): string[] {
  if (!document) return [];
  const display = recordOf(document.display);
  const metadata = recordOf(document.metadata);
  return [...new Set([
    ...stringsOf(display.industry), ...stringsOf(display.industries),
    ...(type === "Block" ? stringsOf(display.category) : []),
    ...stringsOf(metadata.industry), ...stringsOf(metadata.industries),
    ...stringsOf(document.industry), ...stringsOf(document.industries)
  ])];
}

function compositionEntries(type: VisualAssetType, document: VisualDocument | null): Array<{ key: string; label: string }> {
  if (!document) return [];
  const collection = type === "Section" ? document.blocks : type === "PageTemplate" ? document.sections : type === "WebsiteTemplate" ? document.pages : type === "Block" ? document.children : [];
  if (!Array.isArray(collection)) return [];
  return collection.map((entry, index) => {
    const value = recordOf(entry);
    const key = typeof value.assetKey === "string" ? value.assetKey : typeof value.key === "string" ? value.key : `item-${index + 1}`;
    const label = typeof value.name === "string" ? value.name : key.replace(/[-_]/g, " ");
    return { key, label };
  });
}

function VisualAssetGallery({ type, items, loading, onManage, onCreate, client, segment, readOnly = false }: { type: VisualAssetType; items: AdminAssetSummary[]; loading: boolean; onManage: (key: string) => void; onCreate: () => void; client: PlatformCatalogueClient; segment: AdminAssetSegment; readOnly?: boolean }) {
  const [query, setQuery] = useState("");
  const [industry, setIndustry] = useState("All industries");
  const [expanded, setExpanded] = useState<string | null>(null);
  const [documents, setDocuments] = useState<Record<string, VisualDocument>>({});
  const [documentLoading, setDocumentLoading] = useState<string | null>(null);

  async function togglePreview(item: AdminAssetSummary) {
    if (expanded === item.assetKey) { setExpanded(null); return; }
    setExpanded(item.assetKey);
    if (documents[item.assetKey]) return;
    const version = item.latestPublished ?? item.openDraft;
    if (!version?.versionId) return;
    setDocumentLoading(item.assetKey);
    try {
      const result = await client.getVersion(segment, item.assetKey, version.versionId);
      if (result.value.document) setDocuments(current => ({ ...current, [item.assetKey]: result.value.document as VisualDocument }));
    } catch {
      // SMP remains authoritative; the library can still show catalogue metadata.
    } finally {
      setDocumentLoading(current => current === item.assetKey ? null : current);
    }
  }
  const industries = ["All industries", "Retail & Grocery", "Healthcare", "Education", "Hospitality", "Professional Services", "Manufacturing", "Real Estate"];
  const enriched = useMemo(() => items.map(item => { const document = documents[item.assetKey] ?? documentOf(item); return { item, document, industries: industryLabels(document, type) }; }), [items, documents, type]);
  const filtered = useMemo(() => enriched.filter(({ item, industries: tags }) => {
    const haystack = (item.name + " " + item.assetKey + " " + (item.description ?? "")).toLowerCase();
    return (!query.trim() || haystack.includes(query.trim().toLowerCase())) &&
      (industry === "All industries" || tags.some(tag => tag.toLowerCase() === industry.toLowerCase()));
  }), [enriched, query, industry]);
  const labels = { Element: "UI elements", Block: "Reusable blocks", Section: "Website sections", PageTemplate: "Page layouts", WebsiteTemplate: "Complete websites" };
  const descriptions = {
    Element: "Browse interface elements with a live component treatment preview.",
    Block: "Explore reusable content compositions such as hero banners, feature grids, testimonials and calls to action.",
    Section: "Browse complete website sections, inspect their ordered Block composition and identify industry-specific variants.",
    PageTemplate: "Explore complete page layouts and inspect the Sections that define each page.",
    WebsiteTemplate: "Explore multi-page website foundations, their page structure and supported industry variants."
  };
  const createLabel = type === "PageTemplate" ? "page template" : type === "WebsiteTemplate" ? "website template" : type.toLowerCase();
  return <div className="studio-visual-library">
    <div className="studio-visual-library__intro">
      <div><span className="studio-visual-library__kicker">DRUCHI STUDIO · VISUAL LIBRARY</span><h2>{labels[type]}</h2><p>{descriptions[type]}</p></div>
      <div className="studio-visual-library__count"><strong>{filtered.length}</strong><span>assets shown</span></div>
    </div>
    <div className="studio-visual-library__toolbar">
      <label className="studio-visual-library__search"><span>Search library</span><Input value={query} onValueChange={setQuery} placeholder={type === "WebsiteTemplate" ? "Search website templates…" : "Search by name or description…"}/></label>
      <label className="studio-visual-library__industry"><span>Industry</span><select value={industry} onChange={event => setIndustry(event.target.value)}>{industries.map(value => <option key={value}>{value}</option>)}</select></label>
      {!readOnly ? <Button type="button" action="add" onClick={onCreate}>Create {createLabel}</Button> : null}
    </div>
    {loading ? <p className="empty" role="status">Loading visual library…</p> : filtered.length === 0 ? <div className="studio-visual-library__empty"><strong>{items.length ? "No matching assets" : "Your visual library is ready to populate"}</strong><p>{items.length ? industry !== "All industries" ? `No assets are explicitly tagged for ${industry}. Add industry metadata to the asset definition or choose another filter.` : "Try a different search term." : "Create catalogue assets to see their visual previews here. Each asset will appear as a browsable visual card."}</p></div> : <div className={"studio-visual-library__grid studio-visual-library__grid--" + type.toLowerCase()}>
      {filtered.map(({ item, document, industries: tags }, index) => {
        const entries = compositionEntries(type, document);
        const isExpanded = expanded === item.assetKey;
        return <article className={"studio-visual-card" + (isExpanded ? " is-expanded" : "")} key={item.assetKey}>
          <button className="studio-visual-card__preview-button" type="button" aria-expanded={isExpanded} aria-label={"Preview " + item.name} onClick={() => void togglePreview(item)}>
            <VisualAssetPreview type={type} index={index} name={item.name} entries={entries}/>
            <span className="studio-visual-card__preview-hint">{isExpanded ? "Close preview details" : "Open visual preview"}</span>
          </button>
          <div className="studio-visual-card__content">
            <div className="studio-visual-card__eyebrow">{type.replace("Template", " template")} <span>·</span> {item.assetKey}</div>
            <h3>{item.name}</h3><p>{item.description || "Reusable, governed Studio asset."}</p>
            {tags.length > 0 ? <div className="studio-visual-card__tags">{tags.map(tag => <span key={tag}>{tag}</span>)}</div> : <div className="studio-visual-card__tags studio-visual-card__tags--muted"><span>Industry not tagged</span></div>}
            <div className="studio-visual-card__status"><span className={item.latestPublished ? "is-published" : "is-draft"}>{item.latestPublished ? "Published" : "Draft only"}</span><span>{item.versionCount} versions</span><span>{entries.length} {type === "Section" ? "blocks" : type === "PageTemplate" ? "sections" : type === "WebsiteTemplate" ? "pages" : "composition items"}</span></div>
            {isExpanded ? <div className="studio-visual-card__details">
              <strong>{type === "WebsiteTemplate" ? "Website page structure" : type === "PageTemplate" ? "Page section structure" : type === "Section" ? "Section block structure" : "Asset structure"}</strong>
              {documentLoading === item.assetKey ? <p role="status">Loading the selected SMP version document…</p> : entries.length > 0 ? <ol>{entries.map((entry, entryIndex) => <li key={entry.key}><span>{String(entryIndex + 1).padStart(2, "0")}</span>{entry.label}</li>)}</ol> : <p>{document ? "No composition items are defined in this version yet." : "The selected version document is not available to this session."}</p>}
              <span>{document ? "Structure read from the selected catalogue version" : "Preview metadata unavailable"} · Immutable version history</span>
            </div> : null}
            <div className="studio-visual-card__actions"><Button type="button" size="sm" variant="outline" onClick={() => void togglePreview(item)}>{isExpanded ? "Hide details" : "Preview details"}</Button>{!readOnly ? <Button type="button" size="sm" onClick={() => onManage(item.assetKey)}>Manage versions</Button> : null}</div>
          </div>
        </article>;
      })}
    </div>}
  </div>;
}

function VisualAssetPreview({ type, index, name, entries }: { type: VisualAssetType; index: number; name: string; entries: Array<{ key: string; label: string }> }) {
  const accent = index % 3;
  const composition = entries.slice(0, type === "WebsiteTemplate" ? 4 : 3);
  return <div className={"studio-preview studio-preview--" + type.toLowerCase() + " studio-preview--tone-" + accent} aria-label={`Structure preview for ${name}`}>
    {type === "Element" ? <div className="studio-preview__element"><span className="studio-preview__element-label">BUTTON</span><strong>{name || "Explore more"}</strong><span className="studio-preview__element-secondary">Secondary action</span><div className="studio-preview__element-input"><i/> Enter your email</div></div> : null}
    {type === "Block" ? <div className="studio-preview__block"><div className="studio-preview__block-copy"><i/><b>{name || "Build something great"}</b><span>Thoughtful content, clear message and a focused action.</span><em>Explore more →</em></div><div className="studio-preview__block-art"><i/><i/><i/></div></div> : null}
    {type === "Section" ? <div className="studio-preview__section"><div className="studio-preview__mini-nav"><b>SECTION</b><span>{entries.length} blocks</span></div><div className="studio-preview__section-hero"><b>{name || "Website section"}</b><span>Section composition preview</span></div><div className="studio-preview__composition-list">{composition.length ? composition.map((entry, entryIndex) => <span key={entry.key}><i>{String(entryIndex + 1).padStart(2, "0")}</i>{entry.label}</span>) : <span className="is-empty">No Blocks added yet</span>}</div></div> : null}
    {type === "PageTemplate" ? <div className="studio-preview__page"><div className="studio-preview__mini-nav"><b>PAGE TEMPLATE</b><span>{entries.length} sections</span></div><div className="studio-preview__page-hero"><b>{name || "Page template"}</b><span>Page layout and section order</span></div><div className="studio-preview__composition-list">{composition.length ? composition.map((entry, entryIndex) => <span key={entry.key}><i>{String(entryIndex + 1).padStart(2, "0")}</i>{entry.label}</span>) : <span className="is-empty">No Sections added yet</span>}</div><div className="studio-preview__page-footer"/></div> : null}
    {type === "WebsiteTemplate" ? <div className="studio-preview__website"><div className="studio-preview__website-browser"><i/><i/><i/><span>WEBSITE TEMPLATE</span></div><div className="studio-preview__website-home"><b>{name || "Website template"}</b><span>Multi-page website structure</span><i/></div><div className="studio-preview__website-pages">{composition.length ? composition.map((entry, entryIndex) => <div key={entry.key}><b>{entry.label}</b><i/><small>Page {entryIndex + 1}</small></div>) : <div className="studio-preview__website-empty">No pages added yet</div>}</div></div> : null}
  </div>;
}

// -- Catalogue and version history ------------------------------------------------------------------------------------

// -- Catalogue and version history ------------------------------------------------------------------------------------

function AssetCatalogue({ client, section, surface = "smp" }: { client: PlatformCatalogueClient; section: "Admin Templates" | "Admin Themes" | "Visual Treatments" | "Element Catalogue" | "Block Catalogue" | "Section Catalogue" | "Page Template Catalogue" | "Website Template Catalogue"; surface?: "smp" | "studio-library" }) {
  const kind = segmentOf[section];
  const [items, setItems] = useState<AdminAssetSummary[]>([]);
  const [selected, setSelected] = useState<string | null>(null);
  const [permissions, setPermissions] = useState<readonly string[]>([]);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [loading, setLoading] = useState(true);
  const [creating, setCreating] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [list, perms] = await Promise.all([client.listAssets(kind.segment), client.permissions()]);
      setItems(list);
      setPermissions(perms.permissions);
      setProblem(null);
    } catch (reason) {
      setProblem(toProblem(reason));
    } finally {
      setLoading(false);
    }
  }, [client, kind.segment]);

  useEffect(() => { setSelected(null); void load(); }, [load]);

  return (
    <>
      {surface !== "studio-library" ? <Heading eyebrow="ADMIN EXPERIENCE" title={section} description={`Governed ${kind.singular} versions. Published versions are immutable. Publishing never changes an application default or an existing tenant.`} /> : null}
      <ProblemNotice problem={problem} />
      <section className="panel">
        {surface !== "studio-library" ? <div className="panel-head">
          <div><h3>{section}</h3><p>{items.length} in the catalogue</p></div>
          {permissions.includes("admin-experience.draft.write") ? <Button type="button" action="add" onClick={() => setCreating(true)}>New {kind.singular}</Button> : null}
        </div> : null}
        {kind.type === "Element" || kind.type === "Block" || kind.type === "Section" || kind.type === "PageTemplate" || kind.type === "WebsiteTemplate" ? (
          <VisualAssetGallery
            type={kind.type}
            items={items}
            loading={loading}
            onManage={setSelected}
            onCreate={() => setCreating(true)}
            client={client}
            segment={kind.segment}
            readOnly={surface === "studio-library"}
          />
        ) : (
          <DataTable<AdminAssetSummary>
            label={section + " catalogue"}
            data={items}
            loading={loading}
            getRowId={(row) => row.assetKey}
            empty={<p className="empty">Nothing here yet.</p>}
            columns={[
              { id: "name", header: "Name", accessor: (row) => row.name },
              { id: "key", header: "Key", accessor: (row) => row.assetKey },
              { id: "latest", header: "Latest published", accessor: (row) => row.latestPublished?.version ?? "None" },
              { id: "draft", header: "Open draft", accessor: (row) => (row.openDraft ? row.openDraft.version + " (" + row.openDraft.status + ")" : "") },
              { id: "versions", header: "Versions", accessor: (row) => row.versionCount },
              { id: "updated", header: "Updated", accessor: (row) => formatTime(row.updatedAtUtc) },
              { id: "open", header: "", enableSorting: false, enableFiltering: false, cell: ({ row }) => <Button type="button" size="sm" variant="outline" onClick={() => setSelected(row.assetKey)}>Version history</Button> }
            ]}
          />
        )}
      </section>
      {creating ? <CreateAsset client={client} kind={kind} onClose={() => setCreating(false)} onCreated={(key) => { setCreating(false); setSelected(key); void load(); }} /> : null}
      {selected ? <VersionHistory client={client} segment={kind.segment} assetKey={selected} permissions={permissions} onChanged={load} /> : null}
    </>
  );
}

function CreateAsset({ client, kind, onClose, onCreated }: { client: PlatformCatalogueClient; kind: (typeof segmentOf)[keyof typeof segmentOf]; onClose: () => void; onCreated: (key: string) => void }) {
  const [assetKey, setAssetKey] = useState("");
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [document, setDocument] = useState(kind.starter);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit() {
    let parsed: Record<string, unknown>;
    try {
      parsed = JSON.parse(document) as Record<string, unknown>;
    } catch {
      setProblem({ title: "The document is not valid JSON", detail: "Fix the JSON and try again.", errors: [] });
      return;
    }
    setBusy(true);
    try {
      const collectionName = kind.type === "Section" ? "blocks" : kind.type === "PageTemplate" ? "sections" : kind.type === "WebsiteTemplate" ? "pages" : null;
      const targetType = kind.type === "Section" ? "Block" : kind.type === "PageTemplate" ? "Section" : kind.type === "WebsiteTemplate" ? "PageTemplate" : null;
      const entries = collectionName && Array.isArray(parsed[collectionName]) ? parsed[collectionName] as Array<Record<string, unknown>> : [];
      const references: CatalogueAssetReference[] = targetType ? entries.map(entry => ({
        assetType: targetType,
        assetKey: String(entry.assetKey ?? ""),
        versionId: String(entry.versionId ?? "")
      })) : [];
      const created = await client.createAsset({ assetType: kind.type as Parameters<PlatformCatalogueClient["createAsset"]>[0]["assetType"], assetKey, name, description, document: parsed, references });
      onCreated(created.value.assetKey);
    } catch (reason) {
      setProblem(toProblem(reason));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="studio-modal-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget && !busy) onClose(); }}>
      <section className="studio-asset-modal" role="dialog" aria-modal="true" aria-labelledby="studio-asset-modal-title">
        <header className="studio-asset-modal__header">
          <div>
            <div className="eyebrow">{kind.type.toUpperCase()} CATALOGUE / DRAFT AUTHORING</div>
            <h2 id="studio-asset-modal-title">Create {kind.singular}</h2>
            <p>Define the catalogue identity and runtime contract. The draft remains private until it passes validation and is published.</p>
          </div>
          <button className="studio-modal-close" type="button" aria-label="Close editor" onClick={onClose} disabled={busy}>×</button>
        </header>
        <div className="studio-asset-modal__body">
          <ProblemNotice problem={problem} />
          <section className="studio-editor-section">
            <div className="studio-editor-section__heading"><span>01</span><div><h3>Catalogue details</h3><p>Stable identity and human-readable information.</p></div></div>
            <div className="studio-form-grid">
              <label className="studio-field"><span>Asset key <b>*</b></span><Input value={assetKey} onValueChange={setAssetKey} placeholder="finance-classic" /><small>Unique identifier. Use lowercase letters, numbers and hyphens.</small></label>
              <label className="studio-field"><span>Display name <b>*</b></span><Input value={name} onValueChange={setName} placeholder="Finance action button" /></label>
              <label className="studio-field studio-field--wide"><span>Description</span><Textarea value={description} onValueChange={setDescription} rows={2} placeholder="Describe the purpose and intended use of this catalogue asset." /></label>
            </div>
          </section>
          {kind.type === "Element" ? <ElementDefinitionEditor document={document} onChange={setDocument} /> : <section className="studio-editor-section"><div className="studio-editor-section__heading"><span>02</span><div><h3>Asset document</h3><p>JSON definition for this catalogue asset.</p></div></div><label className="studio-field"><span>Definition (JSON)</span><Textarea value={document} onValueChange={setDocument} rows={14} spellCheck={false} /></label></section>}
          {kind.type === "Element" ? <ElementAdapterPreview document={document} /> : null}
        </div>
        <footer className="studio-asset-modal__footer">
          <span className="studio-save-note">Drafts are saved to the platform catalogue.</span>
          <div><Button type="button" variant="outline" onClick={onClose} disabled={busy}>Cancel</Button><Button type="button" onClick={() => void submit()} loading={busy}>Save draft</Button></div>
        </footer>
      </section>
    </div>
  );
}


type ElementPropertyKey = "variant" | "size" | "disabled" | "type";

function ElementDefinitionEditor({ document, onChange }: { document: string; onChange: (value: string) => void }) {
  let parsed: Record<string, unknown> = {};
  try { parsed = JSON.parse(document) as Record<string, unknown>; } catch { parsed = {}; }
  const display = (parsed.display && typeof parsed.display === "object" ? parsed.display : {}) as Record<string, unknown>;
  const compatibility = (parsed.compatibility && typeof parsed.compatibility === "object" ? parsed.compatibility : {}) as Record<string, unknown>;
  const schema = (parsed.properties && typeof parsed.properties === "object" ? parsed.properties : {}) as Record<string, unknown>;
  const definitions = (schema.properties && typeof schema.properties === "object" ? schema.properties : {}) as Record<string, unknown>;
  const enabled = (key: ElementPropertyKey) => Object.prototype.hasOwnProperty.call(definitions, key);
  function update(nextDisplay: Record<string, unknown>, nextDefinitions: Record<string, unknown>) {
    onChange(JSON.stringify({ ...parsed, schemaVersion: 1, exportId: "eaos.ui.Button", display: nextDisplay, compatibility: { uiPackage: "@eaos/ui", runtimeMin: "1.0.0", runtimeMaxMajor: 1, ...compatibility }, properties: { type: "object", additionalProperties: false, ...schema, properties: { content: { type: "string", minLength: 1, maxLength: 120 }, ...nextDefinitions }, required: ["content"] }, slots: [] }, null, 2));
  }
  function setDisplay(key: string, value: string) { update({ name: "Button", category: "Actions", ...display, [key]: value }, definitions); }
  function toggle(key: ElementPropertyKey, checked: boolean) {
    const next = { ...definitions };
    if (!checked) delete next[key];
    else if (key === "variant") next.variant = { type: "string", enum: ["default", "secondary", "outline", "ghost", "success", "danger", "info"] };
    else if (key === "size") next.size = { type: "string", enum: ["sm", "md", "lg"] };
    else if (key === "disabled") next.disabled = { type: "boolean" };
    else next.type = { type: "string", enum: ["button", "submit", "reset"] };
    update({ name: "Button", category: "Actions", ...display }, next);
  }
  return (
    <section className="studio-editor-section" aria-label="Element definition editor">
      <div className="studio-editor-section__heading"><span>02</span><div><h3>Element definition</h3><p>Configure the registered Button adapter and the properties available to page authors.</p></div></div>
      <div className="studio-form-grid">
        <label className="studio-field"><span>Element display name</span><Input value={typeof display.name === "string" ? display.name : "Button"} onValueChange={(value) => setDisplay("name", value)} /></label>
        <label className="studio-field"><span>Category</span><Input value={typeof display.category === "string" ? display.category : "Actions"} onValueChange={(value) => setDisplay("category", value)} /></label>
        <label className="studio-field studio-field--wide"><span>Element description</span><Textarea value={typeof display.description === "string" ? display.description : ""} onValueChange={(value) => setDisplay("description", value)} rows={2} placeholder="Explain what this element does and when it should be used." /></label>
      </div>
      <div className="studio-property-card">
        <div><h4>Configurable properties</h4><p>Choose which Button options page authors can configure. The content property is always required.</p></div>
        <div className="studio-property-list">
          <label><span><strong>Variant</strong><small>Visual appearance: default, outline, ghost and more.</small></span><Switch value={enabled("variant")} onValueChange={(value) => toggle("variant", value)} /></label>
          <label><span><strong>Size</strong><small>Small, medium or large.</small></span><Switch value={enabled("size")} onValueChange={(value) => toggle("size", value)} /></label>
          <label><span><strong>Disabled state</strong><small>Allow authors to disable the Button.</small></span><Switch value={enabled("disabled")} onValueChange={(value) => toggle("disabled", value)} /></label>
          <label><span><strong>HTML button type</strong><small>Button, submit or reset.</small></span><Switch value={enabled("type")} onValueChange={(value) => toggle("type", value)} /></label>
        </div>
      </div>
      <div className="studio-runtime-note"><span className="studio-runtime-note__dot" /><div><strong>Registered runtime adapter</strong><small>@eaos/ui · eaos.ui.Button · schema version 1</small></div></div>
    </section>
  );
}

function ElementAdapterPreview({ document }: { document: string }) {
  let displayName = "Button";
  let exportId = "eaos.ui.Button";
  let properties: string[] = [];
  let valid = false;
  try {
    const parsed = JSON.parse(document) as { exportId?: unknown; display?: { name?: unknown }; properties?: { properties?: Record<string, unknown> } };
    if (typeof parsed.exportId === "string") exportId = parsed.exportId;
    if (typeof parsed.display?.name === "string") displayName = parsed.display.name;
    properties = parsed.properties?.properties ? Object.keys(parsed.properties.properties) : [];
    valid = true;
  } catch {
    // The editor reports JSON errors on save; the preview stays in a safe empty state while editing.
  }
  const adapter = valid ? getElementAdapter(exportId) : null;
  return (
    <section className="panel" aria-label="Element adapter preview">
      <div className="panel-head"><div><h3>Element preview</h3><p>{valid ? displayName + " · " + exportId : "Enter valid JSON to inspect this Element definition."}</p></div></div>
      {adapter ? <div className="panel-actions">{adapter.renderPreview()}<span className="muted">Rendered by the registered {adapter.packageName} adapter ({adapter.componentName}).</span></div> : <p className="muted">No visual adapter is registered for this export identifier. This Element cannot be previewed or used until an approved adapter is implemented.</p>}
      {adapter ? <p className="muted">Registered properties: {adapter.supportedProperties.join(", ")}</p> : null}
      {properties.length > 0 ? <p className="muted">Declared properties: {properties.join(", ")}</p> : null}
    </section>
  );
}
function VersionHistory({ client, segment, assetKey, permissions, onChanged }: { client: PlatformCatalogueClient; segment: AdminAssetSegment; assetKey: string; permissions: readonly string[]; onChanged: () => Promise<void> }) {
  const [detail, setDetail] = useState<AdminAssetDetail | null>(null);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [report, setReport] = useState<AdminValidationReport | null>(null);
  const [bump, setBump] = useState("minor");
  const [editing, setEditing] = useState<AdminVersionDto | null>(null);

  const load = useCallback(async () => {
    try {
      setDetail((await client.getAsset(segment, assetKey)).value);
      setProblem(null);
    } catch (reason) {
      setProblem(toProblem(reason));
    }
  }, [client, segment, assetKey]);
  useEffect(() => { setReport(null); setEditing(null); void load(); }, [load]);

  async function changed() {
    setEditing(null);
    await load();
    await onChanged();
  }

  const canWrite = permissions.includes("admin-experience.draft.write");
  const hasOpenDraft = detail?.versions.some((version) => ["Draft", "Submitted", "ValidationFailed", "Validated"].includes(version.status)) ?? false;

  return (
    <section className="panel" aria-label="Version history">
      <div className="panel-head">
        <div><h3>Version history: {detail?.name ?? assetKey}</h3><p>{detail?.description}</p></div>
        {canWrite && !hasOpenDraft && detail?.versions.some((version) => version.status === "Published") ? (
          <span className="panel-actions">
            <Select aria-label="Version bump" value={bump} onValueChange={setBump}><option value="patch">Patch</option><option value="minor">Minor</option><option value="major">Major</option></Select>
            <Button type="button" onClick={() => void client.createVersion(segment, assetKey, bump as "patch" | "minor" | "major").then(changed, (reason) => setProblem(toProblem(reason)))}>New version</Button>
          </span>
        ) : null}
      </div>
      <ProblemNotice problem={problem} />
      {report ? <ValidationReport report={report} /> : null}
      <DataTable<AdminVersionDto>
        label="Versions"
        data={detail?.versions ?? []}
        getRowId={(row) => row.versionId}
        columns={[
          { id: "version", header: "Version", accessor: (row) => row.version },
          { id: "status", header: "Status", accessor: (row) => (row.status === "ValidationFailed" && row.validationSummary ? `${row.status}: ${row.validationSummary}` : row.status) },
          { id: "scope", header: "Published to", accessor: (row) => (row.scope ? `${row.scope.kind}${row.scope.values.length ? `: ${row.scope.values.join(", ")}` : ""}` : "") },
          { id: "by", header: "Author", accessor: (row) => row.createdBy },
          { id: "published", header: "Published", accessor: (row) => formatTime(row.publishedAtUtc) },
          { id: "actions", header: "Actions", enableSorting: false, enableFiltering: false, cell: ({ row }) => <VersionActions client={client} segment={segment} version={row} permissions={permissions} onChanged={changed} onReport={setReport} onProblem={setProblem} onEdit={setEditing} /> }
        ]}
      />
      {editing ? <EditDraft client={client} segment={segment} version={editing} onClose={() => setEditing(null)} onSaved={changed} /> : null}
    </section>
  );
}

function ValidationReport({ report }: { report: AdminValidationReport }) {
  return (
    <div role="status" className="panel">
      <strong>{report.ok ? "Validation passed" : "Validation found problems"}</strong>
      {report.issues.length > 0 ? <ul>{report.issues.map((issue, index) => <li key={`${issue.path}-${index}`}>[{issue.severity}] <code>{issue.path}</code> {issue.message}</li>)}</ul> : null}
    </div>
  );
}

/** Edits one open draft in place. A published, submitted or validated version is never edited. */
function EditDraft({ client, segment, version, onClose, onSaved }: { client: PlatformCatalogueClient; segment: AdminAssetSegment; version: AdminVersionDto; onClose: () => void; onSaved: () => Promise<void> }) {
  const [name, setName] = useState(version.name);
  const [description, setDescription] = useState(version.description);
  const [document, setDocument] = useState("");
  const [eTag, setETag] = useState(version.eTag);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let cancelled = false;
    client.getVersion(segment, version.assetKey, version.versionId).then(
      (loaded) => { if (!cancelled) { setDocument(JSON.stringify(loaded.value.document ?? {}, null, 2)); if (loaded.eTag) setETag(loaded.eTag); } },
      (reason) => { if (!cancelled) setProblem(toProblem(reason)); }
    );
    return () => { cancelled = true; };
  }, [client, segment, version.assetKey, version.versionId]);

  async function save() {
    let parsed: Record<string, unknown>;
    try {
      parsed = JSON.parse(document) as Record<string, unknown>;
    } catch {
      setProblem({ title: "The document is not valid JSON", detail: "Fix the JSON and try again.", errors: [] });
      return;
    }
    setBusy(true);
    try {
      await client.updateDraft(segment, version.assetKey, version.versionId, eTag, { name, description, document: parsed });
      await onSaved();
    } catch (reason) {
      setProblem(toProblem(reason));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="studio-modal-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget && !busy) onClose(); }}>
      <section className="studio-asset-modal" role="dialog" aria-modal="true" aria-labelledby="studio-edit-draft-title">
        <header className="studio-asset-modal__header">
          <div><div className="eyebrow">ELEMENT CATALOGUE / DRAFT AUTHORING</div><h2 id="studio-edit-draft-title">Edit draft {version.version}</h2><p>Update this draft version. Published versions remain immutable; saving does not publish or assign the draft.</p></div>
          <button className="studio-modal-close" type="button" aria-label="Close editor" onClick={onClose} disabled={busy}>×</button>
        </header>
        <div className="studio-asset-modal__body">
          <ProblemNotice problem={problem} />
          <section className="studio-editor-section">
            <div className="studio-editor-section__heading"><span>01</span><div><h3>Draft details</h3><p>Update the display information for this version.</p></div></div>
            <div className="studio-form-grid">
              <label className="studio-field"><span>Display name</span><Input value={name} onValueChange={setName} /></label>
              <label className="studio-field"><span>Description</span><Input value={description} onValueChange={setDescription} /></label>
              <label className="studio-field studio-field--wide"><span>Definition (JSON)</span><Textarea value={document} onValueChange={setDocument} rows={16} spellCheck={false} /></label>
            </div>
          </section>
        </div>
        <footer className="studio-asset-modal__footer"><span className="studio-save-note">Changes apply to this draft version only.</span><div><Button type="button" variant="outline" onClick={onClose} disabled={busy}>Cancel</Button><Button type="button" onClick={() => void save()} loading={busy}>Save changes</Button></div></footer>
      </section>
    </div>
  );
}

function VersionActions({ client, segment, version, permissions, onChanged, onReport, onProblem, onEdit }: {
  client: PlatformCatalogueClient;
  segment: AdminAssetSegment;
  version: AdminVersionDto;
  permissions: readonly string[];
  onChanged: () => Promise<void>;
  onReport: (report: AdminValidationReport | null) => void;
  onProblem: (problem: Problem | null) => void;
  onEdit?: (version: AdminVersionDto) => void;
}) {
  const [scopeKind, setScopeKind] = useState<"Platform" | "Applications" | "Restricted">("Platform");
  const [scopeValues, setScopeValues] = useState("");
  const [busy, setBusy] = useState(false);
  const can = (permission: string) => permissions.includes(`admin-experience.${permission}`);

  async function run(action: () => Promise<unknown>) {
    setBusy(true);
    onProblem(null);
    try {
      await action();
      await onChanged();
    } catch (reason) {
      onProblem(toProblem(reason));
    } finally {
      setBusy(false);
    }
  }

  const status = version.status;
  const open = status === "Draft" || status === "ValidationFailed";
  const buttons: React.ReactNode[] = [];
  if (open && can("submit")) buttons.push(<Button key="submit" type="button" size="sm" disabled={busy} onClick={() => void run(() => client.submit(segment, version.assetKey, version.versionId, version.eTag))}>Submit</Button>);
  if (open && onEdit && can("draft.write")) buttons.push(<Button key="edit" type="button" size="sm" variant="outline" disabled={busy} onClick={() => onEdit(version)}>Edit</Button>);
  if (open && can("draft.write")) buttons.push(<Button key="delete" type="button" size="sm" variant="outline" disabled={busy} onClick={() => void run(() => client.deleteDraft(segment, version.assetKey, version.versionId, version.eTag))}>Delete</Button>);
  if ((status === "Submitted" || status === "Validated") && (can("validate") || can("draft.write")))
    buttons.push(<Button key="return" type="button" size="sm" variant="outline" disabled={busy} onClick={() => void run(() => client.returnToDraft(segment, version.assetKey, version.versionId, version.eTag))}>Return to draft</Button>);
  if ((status === "Submitted" || status === "Draft") && can("validate"))
    buttons.push(<Button key="validate" type="button" size="sm" disabled={busy} onClick={() => void run(async () => onReport((await client.validate(segment, version.assetKey, version.versionId, version.eTag)).value))}>Validate</Button>);
  if (status === "Validated" && can("publish")) {
    buttons.push(
      <span key="scope">
        <Select aria-label="Publication scope" value={scopeKind} onValueChange={(value) => setScopeKind(value as typeof scopeKind)}>
          <option value="Platform">All applications</option><option value="Applications">Named applications</option><option value="Restricted">Named tenants</option>
        </Select>
        {scopeKind !== "Platform" ? <Input aria-label="Scope values" value={scopeValues} onValueChange={setScopeValues} placeholder={scopeKind === "Applications" ? "commerce, academy" : "tenant ids"} /> : null}
        <Button type="button" size="sm" action="add" disabled={busy} onClick={() => void run(() => client.publish(segment, version.assetKey, version.versionId, version.eTag, { scopeKind, scopeValues: scopeKind === "Platform" ? [] : scopeValues.split(",").map((item) => item.trim()).filter(Boolean) }))}>Publish</Button>
      </span>
    );
  }
  if (status === "Published" && can("deprecate")) buttons.push(<Button key="deprecate" type="button" size="sm" variant="outline" disabled={busy} onClick={() => void run(() => client.deprecate(segment, version.assetKey, version.versionId, version.eTag))}>Deprecate</Button>);
  if ((status === "Published" || status === "Deprecated") && can("retire")) buttons.push(<Button key="retire" type="button" size="sm" variant="danger" disabled={busy} onClick={() => void run(() => client.retire(segment, version.assetKey, version.versionId, version.eTag))}>Retire</Button>);
  return <span className="panel-actions">{buttons.length > 0 ? buttons : <span className="muted">No actions</span>}</span>;
}

// -- Publication management ------------------------------------------------------------------------------------------

function PublicationQueue({ client }: { client: PlatformCatalogueClient }) {
  const [drafts, setDrafts] = useState<AdminVersionDto[]>([]);
  const [permissions, setPermissions] = useState<readonly string[]>([]);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [report, setReport] = useState<AdminValidationReport | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [items, perms] = await Promise.all([client.listDrafts(), client.permissions()]);
      setDrafts(items);
      setPermissions(perms.permissions);
      setProblem(null);
    } catch (reason) {
      setProblem(toProblem(reason));
    } finally {
      setLoading(false);
    }
  }, [client]);
  useEffect(() => { void load(); }, [load]);

  return (
    <>
      <Heading eyebrow="ADMIN EXPERIENCE" title="Publication Management" description="Open drafts waiting to be submitted, validated, or published. Publication chooses who can use a version. It never changes an application default and never moves an existing tenant." />
      <ProblemNotice problem={problem} />
      {report ? <ValidationReport report={report} /> : null}
      <section className="panel">
        <DataTable<AdminVersionDto>
          label="Open drafts"
          data={drafts}
          loading={loading}
          getRowId={(row) => row.versionId}
          empty={<p className="empty">No open drafts.</p>}
          columns={[
            { id: "type", header: "Type", accessor: (row) => row.assetType },
            { id: "key", header: "Key", accessor: (row) => row.assetKey },
            { id: "version", header: "Version", accessor: (row) => row.version },
            { id: "status", header: "Status", accessor: (row) => row.status },
            { id: "author", header: "Author", accessor: (row) => row.createdBy },
            { id: "updated", header: "Updated", accessor: (row) => formatTime(row.updatedAtUtc) },
            { id: "actions", header: "Actions", enableSorting: false, enableFiltering: false, cell: ({ row }) => <VersionActions client={client} segment={segmentForType(row.assetType)} version={row} permissions={permissions} onChanged={load} onReport={setReport} onProblem={setProblem} /> }
          ]}
        />
      </section>
    </>
  );
}

// -- Application defaults and tenant availability --------------------------------------------------------------------

const emptyPolicy: PolicyInput = {
  defaultTemplate: null,
  defaultTheme: null,
  allowedTemplates: [],
  allowedThemes: [],
  allowedTreatments: [],
  allowTenantTemplateSelection: false,
  allowTenantThemeSelection: false,
  allowTenantThemeCustomization: false,
  allowTenantTreatmentCustomization: false,
  allowUserOverride: false
};

function ApplicationDefaults({ client }: { client: PlatformCatalogueClient }) {
  const [applications, setApplications] = useState<AdminApplicationPolicy[]>([]);
  const [applicationCode, setApplicationCode] = useState("");
  const [policy, setPolicy] = useState<PolicyInput>(emptyPolicy);
  const [eTag, setETag] = useState<string | null>(null);
  const [assets, setAssets] = useState<AdminAssetSummary[]>([]);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    void Promise.all([client.listApplications(), client.listAssets()]).then(([apps, list]) => { setApplications(apps); setAssets(list); }, (reason) => setProblem(toProblem(reason)));
  }, [client]);

  async function open(code: string) {
    setApplicationCode(code);
    setNotice(null);
    if (!code) return;
    try {
      const loaded = await client.getPolicy(code);
      const { eTag: tag, applicationCode: _code, ...rest } = loaded.value;
      void _code;
      setPolicy({ ...emptyPolicy, ...rest });
      setETag(tag ?? loaded.eTag);
      setProblem(null);
    } catch (reason) {
      if (reason instanceof AdminExperienceError && reason.status === 404) { setPolicy(emptyPolicy); setETag(null); setProblem(null); return; }
      setProblem(toProblem(reason));
    }
  }

  async function save() {
    setBusy(true);
    try {
      const saved = await client.putPolicy(applicationCode, eTag, policy);
      setETag(saved.value.eTag ?? saved.eTag);
      setNotice("Saved. Existing tenants keep their current selection.");
      setProblem(null);
      setApplications(await client.listApplications());
    } catch (reason) {
      setProblem(toProblem(reason));
    } finally {
      setBusy(false);
    }
  }

  const published = (type: "AdminTemplate" | "Theme" | "VisualTreatment") => assets.filter((asset) => asset.assetType === type && asset.latestPublished);
  const refValue = (ref?: AdminAssetRef | null) => (ref ? `${ref.assetKey}|${ref.versionId ?? ""}` : "");
  const parseRef = (value: string): AdminAssetRef | null => { const [assetKey, versionId] = value.split("|"); return assetKey ? { assetKey, versionId: versionId || null } : null; };
  const toggleKey = (list: readonly AdminAssetRef[], key: string, on: boolean): AdminAssetRef[] => (on ? [...list.filter((item) => item.assetKey !== key), { assetKey: key, versionId: null }] : list.filter((item) => item.assetKey !== key));

  return (
    <>
      <Heading eyebrow="ADMIN EXPERIENCE" title="Application Defaults and Tenant Availability" description="Choose the default template and theme for an application, which published assets tenants may choose from, and what a tenant may customize. Changing a default does not move tenants who already chose." />
      <ProblemNotice problem={problem} />
      {notice ? <p role="status">{notice}</p> : null}
      <section className="panel">
        <label>Application
          <Select value={applicationCode} onValueChange={(code) => void open(code)}>
            <option value="">Choose an application</option>
            {["commerce", "academy", ...applications.map((item) => item.applicationCode)].filter((code, index, all) => all.indexOf(code) === index).map((code) => <option key={code} value={code}>{code}</option>)}
          </Select>
        </label>
        {applicationCode ? (
          <>
            <label>Default template
              <Select value={refValue(policy.defaultTemplate)} onValueChange={(value) => setPolicy({ ...policy, defaultTemplate: parseRef(value) })}>
                <option value="">Platform fallback</option>
                {published("AdminTemplate").map((asset) => <option key={asset.assetKey} value={`${asset.assetKey}|${asset.latestPublished!.versionId}`}>{asset.name} {asset.latestPublished!.version}</option>)}
              </Select>
            </label>
            <label>Default theme
              <Select value={refValue(policy.defaultTheme)} onValueChange={(value) => setPolicy({ ...policy, defaultTheme: parseRef(value) })}>
                <option value="">Platform fallback</option>
                {published("Theme").map((asset) => <option key={asset.assetKey} value={`${asset.assetKey}|${asset.latestPublished!.versionId}`}>{asset.name} {asset.latestPublished!.version}</option>)}
              </Select>
            </label>
            {([["Templates tenants may choose", "AdminTemplate", "allowedTemplates"], ["Themes tenants may choose", "Theme", "allowedThemes"], ["Visual treatments tenants may choose", "VisualTreatment", "allowedTreatments"]] as const).map(([label, type, field]) => (
              <fieldset key={field}>
                <legend>{label}</legend>
                {published(type).map((asset) => (
                  <label key={asset.assetKey}>
                    <input type="checkbox" checked={policy[field].some((item) => item.assetKey === asset.assetKey)} onChange={(event) => setPolicy({ ...policy, [field]: toggleKey(policy[field], asset.assetKey, event.target.checked) })} /> {asset.name}
                  </label>
                ))}
              </fieldset>
            ))}
            <label>Tenants may select a template <Switch value={policy.allowTenantTemplateSelection} onValueChange={(value) => setPolicy({ ...policy, allowTenantTemplateSelection: value })} /></label>
            <label>Tenants may choose a theme <Switch value={policy.allowTenantThemeSelection} onValueChange={(value) => setPolicy({ ...policy, allowTenantThemeSelection: value })} /></label>
            <label>Tenants may customize the theme (typography scale, density, primary and accent colors) <Switch value={policy.allowTenantThemeCustomization} onValueChange={(value) => setPolicy({ ...policy, allowTenantThemeCustomization: value })} /></label>
            <label>Tenants may customize the visual treatment (light or dark mode, slot) <Switch value={policy.allowTenantTreatmentCustomization} onValueChange={(value) => setPolicy({ ...policy, allowTenantTreatmentCustomization: value })} /></label>
            <p role="note">Individual-user overrides are not available yet. They need a per-user preference store.</p>
            <div className="panel-actions"><Button type="button" onClick={() => void save()} loading={busy}>Save application policy</Button></div>
          </>
        ) : null}
      </section>
    </>
  );
}

// -- Audit history ---------------------------------------------------------------------------------------------------

function AuditHistory({ client }: { client: PlatformCatalogueClient }) {
  const [entries, setEntries] = useState<AdminAuditEntry[]>([]);
  const [total, setTotal] = useState(0);
  const [type, setType] = useState("");
  const [key, setKey] = useState("");
  const [problem, setProblem] = useState<Problem | null>(null);

  const load = useCallback(async () => {
    try {
      const page = await client.readAudit({ type: type || undefined, key: key || undefined, pageSize: 100 });
      setEntries(page.items);
      setTotal(page.total);
      setProblem(null);
    } catch (reason) {
      setProblem(toProblem(reason));
    }
  }, [client, type, key]);
  useEffect(() => { void load(); }, [load]);

  return (
    <>
      <Heading eyebrow="ADMIN EXPERIENCE" title="Audit History" description="Every catalogue change and every denied attempt. Entries are append-only." />
      <ProblemNotice problem={problem} />
      <section className="panel">
        <div className="panel-actions">
          <Select aria-label="Asset type" value={type} onValueChange={setType}><option value="">All types</option><option value="admin-templates">Templates</option><option value="themes">Themes</option><option value="treatments">Visual treatments</option></Select>
          <Input aria-label="Asset key" value={key} onValueChange={setKey} placeholder="Asset key" />
        </div>
        <DataTable<AdminAuditEntry>
          label={`Audit history (${total})`}
          data={entries}
          getRowId={(row) => String(row.id)}
          columns={[
            { id: "when", header: "When", accessor: (row) => formatTime(row.occurredAtUtc) },
            { id: "actor", header: "Actor", accessor: (row) => row.actorId },
            { id: "action", header: "Action", accessor: (row) => row.action },
            { id: "asset", header: "Asset", accessor: (row) => [row.assetType, row.assetKey].filter(Boolean).join(" ") },
            { id: "detail", header: "Detail", accessor: (row) => row.detail ?? "" }
          ]}
        />
      </section>
    </>
  );
}
