import { useMemo, useState } from "react";
import {
  ArrowLeft, ArrowRight, Blocks, Box, ChevronDown, Code2, Component, Factory, FileText, Grid2X2,
  Layers3, List, Maximize2, Minimize2, Minus, Monitor, MoreHorizontal,
  Pencil, Plus, Search, ShieldCheck, Smartphone, Tablet
} from "lucide-react";
import {
  Button, FieldGroup, Form, FormField, Input, Textarea, Typography, useFormState
} from "@eaos/ui";
import "./druchi-blocks-library.css";

type Industry =
  | "Retail / Grocery"
  | "Education"
  | "Hospitality"
  | "Distributor / Stockist"
  | "Manufacturing"
  | "Corporate / Professional"
  | "SaaS / Technology"
  | "Non-profit / Community";

type BlockCategory = "Hero" | "Features" | "Product" | "Industries" | "Trust" | "Lead";

type BlockContentField = { key: Extract<keyof BlockContent, string>; label: string; type: "text" | "textarea" | "url"; required: boolean; helpText: string; group: string };

interface BlockRecord {
  id: string;
  name: string;
  description: string;
  industry: Industry;
  category: BlockCategory;
  title: string;
  subtitle: string;
  action: string;
  actionLink: string;
  version: string;
  accent: string;
  icon: typeof Blocks;
  industryProfileId: string;
  variantKey: string;
  variantLabel: string;
  variantKind: "industry-specific" | "cross-industry" | "general-purpose";
  useCases: string[];
  audience: string;
  businessGoal: string;
  contentSchemaStatus: "illustrative-unregistered";
  contentFields: readonly BlockContentField[];
  dependencyStatus: "not-connected";
  compatibilityStatus: "not-verified";
  responsiveStatus: "preview-only";
}

interface BlockContent extends Record<string, unknown> {
  heading: string;
  subHeading: string;
  primaryButtonText: string;
  primaryButtonLink: string;
}

const industries: Industry[] = [
  "Retail / Grocery", "Education", "Hospitality", "Distributor / Stockist",
  "Manufacturing", "Corporate / Professional", "SaaS / Technology", "Non-profit / Community"
];

const records: BlockRecord[] = ([
  { id: "mfg-hero", name: "Hero – Manufacturing", description: "Industrial hero with value, capabilities and enquiry action.", industry: "Manufacturing", category: "Hero", title: "Precision Manufacturing for a Better Tomorrow", subtitle: "Advanced manufacturing solutions with quality, precision and reliability.", action: "Get a Quote", actionLink: "/enquiry", version: "Sample", accent: "industrial", icon: Factory },
  { id: "mfg-capabilities", name: "Capabilities Grid", description: "Showcase key manufacturing capabilities with icons.", industry: "Manufacturing", category: "Features", title: "Our Manufacturing Capabilities", subtitle: "CNC machining, fabrication and assembly.", action: "Explore Capabilities", actionLink: "/capabilities", version: "Sample", accent: "capabilities", icon: Layers3 },
  { id: "mfg-product", name: "Product Highlight", description: "Feature a key product with image, benefits and link.", industry: "Manufacturing", category: "Product", title: "Precision Components", subtitle: "High-quality, custom-engineered components for diverse industries.", action: "View Products", actionLink: "/products", version: "Sample", accent: "product", icon: Box },
  { id: "mfg-industries", name: "Industries Served", description: "Display target industries with icons and short titles.", industry: "Manufacturing", category: "Industries", title: "Industries We Serve", subtitle: "Automotive, aerospace, energy and industrial equipment.", action: "Explore Industries", actionLink: "/industries", version: "Sample", accent: "industries", icon: Grid2X2 },
  { id: "mfg-certifications", name: "Certifications", description: "Showcase quality certifications and compliance.", industry: "Manufacturing", category: "Trust", title: "Certifications & Standards", subtitle: "Quality systems and standards that build confidence.", action: "Our Standards", actionLink: "/quality", version: "Sample", accent: "trust", icon: ShieldCheck },
  { id: "mfg-rfq", name: "RFQ – Enquiry Form", description: "Lead capture for product enquiry and quotation.", industry: "Manufacturing", category: "Lead", title: "Request a Quote", subtitle: "Tell us what you need and our team will get back to you.", action: "Submit Enquiry", actionLink: "/enquiry", version: "Sample", accent: "lead", icon: FileText },
  { id: "retail-hero", name: "Hero – Retail Store", description: "Storefront hero focused on discovery and shopping.", industry: "Retail / Grocery", category: "Hero", title: "Everyday Essentials, Delivered Fresh", subtitle: "Discover trusted products and great value for your family.", action: "Shop Now", actionLink: "/shop", version: "Sample", accent: "retail", icon: Box },
  { id: "edu-courses", name: "Course Discovery", description: "Present learning pathways and course enquiries.", industry: "Education", category: "Features", title: "Find Your Learning Path", subtitle: "Explore programmes designed for your next step.", action: "Explore Courses", actionLink: "/courses", version: "Sample", accent: "education", icon: FileText },
  { id: "hotel-rooms", name: "Room Showcase", description: "Highlight rooms, facilities and booking actions.", industry: "Hospitality", category: "Product", title: "Stay Somewhere Special", subtitle: "Thoughtful spaces and memorable experiences.", action: "Explore Rooms", actionLink: "/rooms", version: "Sample", accent: "hospitality", icon: Box },
  { id: "retail-offer", name: "Offer Banner", description: "Promote time-bound offers with a clear shopping action.", industry: "Retail / Grocery", category: "Lead", title: "Fresh Offers for Every Day", subtitle: "Discover weekly value across everyday essentials.", action: "View Offers", actionLink: "/offers", version: "Sample", accent: "generic", icon: Blocks },
  { id: "retail-category", name: "Category Tile", description: "Guide shoppers into a product category.", industry: "Retail / Grocery", category: "Product", title: "Explore Fresh Produce", subtitle: "Find seasonal fruit, vegetables and pantry staples.", action: "Browse Category", actionLink: "/categories/fresh", version: "Sample", accent: "generic", icon: Grid2X2 },
  { id: "edu-faculty", name: "Faculty Profile", description: "Introduce faculty expertise and student support.", industry: "Education", category: "Trust", title: "Meet Our Faculty", subtitle: "Learn from experienced educators and mentors.", action: "Meet the Team", actionLink: "/faculty", version: "Sample", accent: "generic", icon: Blocks },
  { id: "edu-admissions", name: "Admissions CTA", description: "Guide prospective students through admissions enquiries.", industry: "Education", category: "Lead", title: "Begin Your Application", subtitle: "Our admissions team can help you choose the right programme.", action: "Enquire Now", actionLink: "/admissions", version: "Sample", accent: "generic", icon: FileText },
  { id: "hotel-facility", name: "Facility Highlight", description: "Present a guest facility with a supporting action.", industry: "Hospitality", category: "Features", title: "Thoughtful Facilities", subtitle: "Enjoy spaces designed for comfort and memorable stays.", action: "Explore Facilities", actionLink: "/facilities", version: "Sample", accent: "generic", icon: Blocks },
  { id: "hotel-booking", name: "Booking CTA", description: "Encourage guests to check availability and enquire.", industry: "Hospitality", category: "Lead", title: "Plan Your Stay", subtitle: "Find the right dates and experience for your visit.", action: "Check Availability", actionLink: "/booking", version: "Sample", accent: "generic", icon: FileText },
  { id: "dist-brand", name: "Brand Card", description: "Showcase a distributed brand and its product range.", industry: "Distributor / Stockist", category: "Product", title: "Authorised Brand Partners", subtitle: "Explore trusted brands available through our network.", action: "View Brands", actionLink: "/brands", version: "Sample", accent: "generic", icon: Blocks },
  { id: "dist-rfq", name: "B2B RFQ CTA", description: "Capture technical and bulk quotation requests.", industry: "Distributor / Stockist", category: "Lead", title: "Request Trade Pricing", subtitle: "Share your requirements for a tailored quotation.", action: "Request Pricing", actionLink: "/trade-enquiry", version: "Sample", accent: "generic", icon: FileText },
  { id: "mfg-spec", name: "Specification Panel", description: "Present technical specifications and engineering details.", industry: "Manufacturing", category: "Product", title: "Technical Specifications", subtitle: "Review materials, tolerances and performance characteristics.", action: "Request Datasheet", actionLink: "/specifications", version: "Sample", accent: "generic", icon: Blocks },
  { id: "mfg-application", name: "Industry Application", description: "Explain where manufacturing capabilities are applied.", industry: "Manufacturing", category: "Industries", title: "Engineered for Your Industry", subtitle: "Explore solutions for demanding applications.", action: "Explore Applications", actionLink: "/applications", version: "Sample", accent: "generic", icon: Grid2X2 },
  { id: "corp-service", name: "Service Card", description: "Summarise a professional service and consultation path.", industry: "Corporate / Professional", category: "Features", title: "Advisory Services", subtitle: "Practical expertise aligned to your business priorities.", action: "Explore Services", actionLink: "/services", version: "Sample", accent: "generic", icon: Blocks },
  { id: "corp-team", name: "Team Profile", description: "Introduce professional expertise and leadership.", industry: "Corporate / Professional", category: "Trust", title: "People Behind the Expertise", subtitle: "Meet the specialists who guide each engagement.", action: "Meet Our Team", actionLink: "/team", version: "Sample", accent: "generic", icon: Blocks },
  { id: "saas-feature", name: "Feature Card", description: "Explain a product capability and its customer outcome.", industry: "SaaS / Technology", category: "Features", title: "Workflows That Scale", subtitle: "Connect teams and simplify complex operations.", action: "Explore Features", actionLink: "/features", version: "Sample", accent: "generic", icon: Blocks },
  { id: "saas-demo", name: "Product Demo CTA", description: "Convert interested visitors into product demo requests.", industry: "SaaS / Technology", category: "Lead", title: "See the Platform in Action", subtitle: "Explore how the product can support your team.", action: "Book a Demo", actionLink: "/demo", version: "Sample", accent: "generic", icon: FileText },
  { id: "ngo-programme", name: "Programme Card", description: "Explain a community programme and participation path.", industry: "Non-profit / Community", category: "Features", title: "Community Programmes", subtitle: "Discover initiatives creating measurable local impact.", action: "Explore Programmes", actionLink: "/programmes", version: "Sample", accent: "generic", icon: Blocks },
  { id: "ngo-donation", name: "Donation CTA", description: "Invite supporters to contribute to a defined mission.", industry: "Non-profit / Community", category: "Lead", title: "Help Make a Difference", subtitle: "Support programmes that strengthen our community.", action: "Support the Mission", actionLink: "/donate", version: "Sample", accent: "generic", icon: FileText },
  { id: "ngo-impact", name: "Impact Metric", description: "Communicate programme outcomes and community impact.", industry: "Non-profit / Community", category: "Trust", title: "Our Impact Together", subtitle: "See how community support turns into meaningful outcomes.", action: "Read Impact Report", actionLink: "/impact", version: "Sample", accent: "generic", icon: Blocks }
] as Array<Pick<BlockRecord, "id" | "name" | "description" | "industry" | "category" | "title" | "subtitle" | "action" | "actionLink" | "version" | "accent" | "icon">>).map(item => ({
  ...item,
  industryProfileId: item.industry === "Retail / Grocery" ? "retail-grocery" : item.industry === "Education" ? "education" : item.industry === "Hospitality" ? "hospitality" : item.industry === "Distributor / Stockist" ? "distributor-stockist" : item.industry === "Manufacturing" ? "manufacturing" : item.industry === "Corporate / Professional" ? "corporate-professional-services" : item.industry === "SaaS / Technology" ? "saas-technology" : "nonprofit-community",
  variantKey: item.id,
  variantLabel: item.name,
  variantKind: "industry-specific" as const,
  useCases: [item.category.toLowerCase().replaceAll(" ", "-")],
  audience: item.industry === "Education" ? "Students and families" : item.industry === "Hospitality" ? "Guests and travellers" : item.industry === "Retail / Grocery" ? "Shoppers and households" : "Prospective customers and business buyers",
  businessGoal: item.category === "Lead" ? "Capture qualified enquiries" : item.category === "Trust" ? "Establish credibility" : "Explain value and guide discovery",
  contentSchemaStatus: "illustrative-unregistered" as const,
  contentFields: [
    { key: "heading", label: "Heading", type: "text", required: true, helpText: "Primary visible heading.", group: "Content" },
    { key: "subHeading", label: "Supporting text", type: "textarea", required: false, helpText: "Short supporting description.", group: "Content" },
    { key: "primaryButtonText", label: "Primary action label", type: "text", required: true, helpText: "Visible call-to-action label.", group: "Action" },
    { key: "primaryButtonLink", label: "Primary action link", type: "url", required: true, helpText: "Relative or absolute destination URL.", group: "Action" }
  ] satisfies readonly BlockContentField[],
  dependencyStatus: "not-connected" as const,
  compatibilityStatus: "not-verified" as const,
  responsiveStatus: "preview-only" as const
}));

const categories = ["All Categories", "Hero", "Features", "Product", "Industries", "Trust", "Lead"] as const;
type PreviewMode = "block" | "page";
type Viewport = "desktop" | "tablet" | "mobile";
type InspectorTab = "preview" | "details" | "versions" | "dependencies";

const initialContent: BlockContent = {
  heading: records[0]!.title,
  subHeading: records[0]!.subtitle,
  primaryButtonText: records[0]!.action,
  primaryButtonLink: records[0]!.actionLink
};

export default function DruChiBlocksLibrary({ onManageCatalogue }: { onManageCatalogue?: () => void } = {}) {
  const [industry, setIndustry] = useState<Industry | "All Industries">("Manufacturing");
  const [category, setCategory] = useState<(typeof categories)[number]>("All Categories");
  const [query, setQuery] = useState("");
  const [selectedId, setSelectedId] = useState("mfg-hero");
  const [previewMode, setPreviewMode] = useState<PreviewMode>("block");
  const [viewport, setViewport] = useState<Viewport>("desktop");
  const [tab, setTab] = useState<InspectorTab>("preview");
  const [showEditor, setShowEditor] = useState(true);
  const [workspacePreview, setWorkspacePreview] = useState(false);
  const [zoom, setZoom] = useState(100);
  const [appliedContent, setAppliedContent] = useState<BlockContent>(initialContent);
  const [saveMessage, setSaveMessage] = useState("");

  const selected = records.find(item => item.id === selectedId) ?? records[0]!;
  const form = useFormState<BlockContent>({
    initialValues: {
      heading: selected.title,
      subHeading: selected.subtitle,
      primaryButtonText: selected.action,
      primaryButtonLink: selected.actionLink
    },
    onSubmit: values => {
      setAppliedContent(values);
      setSaveMessage("Preview updated locally. This sample is not published.");
    }
  });

  const filtered = useMemo(() => {
    const term = query.trim().toLowerCase();
    return records.filter(item =>
      (industry === "All Industries" || item.industry === industry) &&
      (category === "All Categories" || item.category === category) &&
      (!term || [item.name, item.description, item.industry, item.category, item.title, ...item.description.split(" ")].join(" ").toLowerCase().includes(term))
    );
  }, [industry, category, query]);

  function selectBlock(item: BlockRecord) {
    setSelectedId(item.id);
    setAppliedContent({ heading: item.title, subHeading: item.subtitle, primaryButtonText: item.action, primaryButtonLink: item.actionLink });
    form.setValue("heading", item.title);
    form.setValue("subHeading", item.subtitle);
    form.setValue("primaryButtonText", item.action);
    form.setValue("primaryButtonLink", item.actionLink);
    setSaveMessage("");
    setPreviewMode("block");
    setTab("preview");
  }

  function resetEditor() {
    const defaults = { heading: selected.title, subHeading: selected.subtitle, primaryButtonText: selected.action, primaryButtonLink: selected.actionLink };
    form.setValue("heading", defaults.heading);
    form.setValue("subHeading", defaults.subHeading);
    form.setValue("primaryButtonText", defaults.primaryButtonText);
    form.setValue("primaryButtonLink", defaults.primaryButtonLink);
    setAppliedContent(defaults);
    setSaveMessage("");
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
              <div className="db-title-line"><span className="db-title-icon"><Box size={30}/></span><div><Typography variant="page-title" as="h1">Blocks Library</Typography><Typography variant="page-description" as="p">Reusable content compositions built with Elements. Available in industry-specific variants.</Typography></div></div>
            </div>
            <Button type="button" disabled={!onManageCatalogue} title={onManageCatalogue ? "Open the governed platform Block catalogue" : "Open this workspace from Web Studio to manage canonical Blocks"} onClick={onManageCatalogue}><span>＋ Create Block</span><ChevronDown size={15}/></Button>
          </div>

          <div className="db-tabs" data-typography-role="tab-label" role="tablist" aria-label="Block lifecycle filters">
            {(["All Blocks", "My Blocks", "Drafts", "Published", "Deprecated"] as const).map((label, index) => <button type="button" role="tab" aria-selected={index === 0} className={index === 0 ? "active" : ""} key={label} disabled={index !== 0} title={index === 0 ? undefined : "Lifecycle catalogue is not connected"}>{label}</button>)}
          </div>

          <div className="db-toolbar">
            <label className="db-filter"><Typography variant="form-label" as="span">Industry</Typography><span className="db-select-wrap"><Factory size={15}/><select data-typography-role="form-value" aria-label="Filter by industry" value={industry} onChange={event => setIndustry(event.target.value as Industry | "All Industries")}><option>All Industries</option>{industries.map(item => <option key={item}>{item}</option>)}</select><ChevronDown size={14}/></span></label>
            <label className="db-filter"><Typography variant="form-label" as="span">Category</Typography><span className="db-select-wrap"><select data-typography-role="form-value" aria-label="Filter by category" value={category} onChange={event => setCategory(event.target.value as typeof category)}>{categories.map(item => <option key={item}>{item}</option>)}</select><ChevronDown size={14}/></span></label>
            <label className="db-filter"><Typography variant="form-label" as="span">Tags</Typography><span className="db-select-wrap"><select data-typography-role="form-value" aria-label="Filter by tag" defaultValue="all"><option value="all">Select tags...</option><option>Responsive</option><option>Lead generation</option><option>Product</option></select><ChevronDown size={14}/></span></label>
            <label className="db-search"><Search size={16}/><input data-typography-role="form-value" data-typography-placeholder="form-placeholder" aria-label="Search blocks" value={query} onChange={event => setQuery(event.target.value)} placeholder="Search blocks..."/></label>
            <div className="db-view-toggle" aria-label="Catalogue view"><button type="button" className="active" aria-label="Grid view"><Grid2X2 size={17}/></button><button type="button" aria-label="List view" disabled><List size={17}/></button></div>
          </div>

          <div className={"db-content" + (workspacePreview ? " workspace-preview" : "")}>
            <section className="db-catalogue" aria-label="Block catalogue">
              <div className="db-results-line"><Typography variant="body-small">{filtered.length} sample blocks · illustrative catalogue data</Typography><Typography variant="caption">Select a card to inspect its preview</Typography></div>
              <div className="db-card-grid">
                {filtered.map(item => {
                  return <button type="button" key={item.id} className={"db-block-card" + (selectedId === item.id ? " selected" : "")} onClick={() => selectBlock(item)}>
                    <BlockArtwork item={item}/>
                    <div className="db-card-copy"><div className="db-card-title"><Typography variant="card-title">{item.name}</Typography><span data-typography-role="badge-label" className="db-industry-chip">{industryCode(item.industry)}</span></div><Typography variant="body-small">{item.description}</Typography><div className="db-card-tags" data-typography-role="badge-label"><span data-typography-role="badge-label">{item.category}</span><span data-typography-role="badge-label">{item.industry}</span></div><div className="db-card-foot" data-typography-role="caption"><Typography variant="caption">Illustrative · not published</Typography><span className="db-sample-status">Sample</span><MoreHorizontal size={16}/></div></div>
                  </button>;
                })}
                {filtered.length === 0 && <div className="db-empty"><Search size={24}/><Typography variant="card-title">No matching Blocks</Typography><Typography variant="body-small">Change the industry, category or search terms.</Typography></div>}
              </div>
            </section>

            <aside className="db-inspector" aria-label="Block inspector">
              {!workspacePreview && <div className="db-inspector-tabs" data-typography-role="tab-label" role="tablist" aria-label="Block inspector tabs">
                {(["preview", "details", "versions", "dependencies"] as const).map(value => <button type="button" role="tab" aria-selected={tab === value} className={tab === value ? "active" : ""} key={value} onClick={() => setTab(value)}>{value[0]!.toUpperCase()+value.slice(1)}</button>)}
              </div>}
              {tab === "preview" && <>
                <div className="db-preview-toolbar"><div className="db-preview-mode"><Typography variant="body-small">Preview:</Typography><div className="db-mode-toggle"><button type="button" className={previewMode === "block" ? "active" : ""} onClick={() => setPreviewMode("block")}>Block Preview</button><button type="button" className={previewMode === "page" ? "active" : ""} onClick={() => setPreviewMode("page")}><Monitor size={14}/> Full Page Preview</button></div></div><div className="db-preview-tools"><div className="db-device-toggle" data-typography-role="button-label" aria-label="Preview viewport">{(["desktop", "tablet", "mobile"] as const).map(value => <button type="button" aria-label={value+" preview"} aria-pressed={viewport === value} className={viewport === value ? "active" : ""} key={value} onClick={() => setViewport(value)}>{value === "desktop" ? <Monitor size={16}/> : value === "tablet" ? <Tablet size={16}/> : <Smartphone size={16}/>}</button>)}</div><div className="db-zoom-controls" aria-label="Preview zoom controls"><button type="button" aria-label="Zoom out" title="Zoom out" disabled={zoom <= 50} onClick={() => setZoom(value => Math.max(50, value - 10))}><Minus size={15}/></button><span aria-live="polite">{zoom}%</span><button type="button" aria-label="Zoom in" title="Zoom in" disabled={zoom >= 150} onClick={() => setZoom(value => Math.min(150, value + 10))}><Plus size={15}/></button><button type="button" aria-label="Reset zoom" title="Reset zoom" onClick={() => setZoom(100)}>100%</button></div><button type="button" className="db-workspace-toggle" onClick={() => setWorkspacePreview(value => !value)}>{workspacePreview ? <Minimize2 size={15}/> : <Maximize2 size={15}/>} {workspacePreview ? "Exit Workspace Preview" : "Workspace Preview"}</button></div></div>
                <div className={"db-preview-scroll "+(viewport === "mobile" ? "mobile" : viewport === "tablet" ? "tablet" : "desktop")} style={{ zoom: zoom / 100 }}>
                  <div className={"db-preview-page "+(previewMode === "page" ? "full-page" : "block-only")}>
                    {previewMode === "page" && <PreviewSiteHeader item={selected} />}
                    <HeroPreview item={selected} content={appliedContent}/>
                    {previewMode === "page" && <FullPageSections item={selected}/>}
                  </div>
                </div>
                {!workspacePreview && <div className="db-editor-heading"><button type="button" onClick={() => setShowEditor(value => !value)} aria-expanded={showEditor}><Pencil size={15}/><Typography variant="card-title">Content Editor (First-Class Form)</Typography><ChevronDown size={16} className={showEditor ? "rotate" : ""}/></button></div>}
                {showEditor && !workspacePreview && <div className="db-editor">
                  <div className="db-editor-note"><ShieldCheck size={15}/><Typography variant="body-small">Edit only the content values. Layout, design and composition remain platform-managed.</Typography></div>
                  <Form form={form} className="db-content-form">
                    <FieldGroup legend="Block content" description="Sample schema fields rendered with EAOS first-class form controls. This schema is illustrative and is not registered in the platform asset catalogue.">
                      {selected.contentFields.map((field, index) => <div key={field.key}>
                        {index === 2 && <Typography variant="form-section-title">Action</Typography>}
                        <FormField label={field.label} required={field.required} description={field.helpText}>
                          {field.type === "textarea"
                            ? <Textarea rows={2} binding={form.register(field.key)} />
                            : <Input type={field.type === "url" ? "url" : "text"} binding={form.register(field.key)} />}
                        </FormField>
                      </div>)}
                    </FieldGroup>
                    <div className="db-form-actions"><Button type="button" variant="outline" onClick={resetEditor}>Reset</Button><Button type="submit">Save Changes</Button></div>
                    {saveMessage && <Typography variant="body-small" role="status" className="db-save-message">{saveMessage}</Typography>}
                  </Form>
                </div>}
              </>}
              {!workspacePreview && tab === "details" && <InspectorDetails item={selected}/>}
              {!workspacePreview && tab === "versions" && <InspectorPlaceholder title="Version history" message="Version history will be populated from the governed platform asset registry. Sample catalogue records do not have published versions."/>}
              {!workspacePreview && tab === "dependencies" && <InspectorPlaceholder title="Composition dependencies" message="Exact Element and Block version dependencies will appear here when the canonical Block registry is connected."/>}
            </aside>
          </div>

          <footer className="db-footer"><span><ShieldCheck size={14}/> Preview workspace · no platform asset changes</span><span>WP-3.0 · Blocks Library</span></footer>
        </section>
      </div>
    </main>
  );
}

function industryCode(industry: Industry) {
  return industry === "Manufacturing" ? "MFG" : industry === "Retail / Grocery" ? "RTL" : industry === "Education" ? "EDU" : industry === "Hospitality" ? "HSP" : industry === "Distributor / Stockist" ? "DST" : industry === "SaaS / Technology" ? "SaaS" : industry === "Non-profit / Community" ? "NPO" : "COR";
}

function BlockArtwork({ item }: { item: BlockRecord }) {
  return <div className={"db-artwork "+item.accent}>
    <div className="db-artwork-badge">{industryCode(item.industry)}</div>
    {item.accent === "industrial" && <div className="db-industrial-art"><Factory size={48}/><div className="db-cranes"><i/><i/><i/></div></div>}
    {item.accent === "capabilities" && <div className="db-art-title"><strong>Our Manufacturing<br/>Capabilities</strong><div className="db-mini-caps"><span>CNC Machining</span><span>Fabrication</span><span>Assembly</span></div></div>}
    {item.accent === "product" && <div className="db-product-art"><Box size={48}/><div><strong>Precision Components</strong><small>Custom engineered</small></div></div>}
    {item.accent === "industries" && <div className="db-art-title"><strong>Industries We Serve</strong><div className="db-mini-caps"><span>Automotive</span><span>Aerospace</span><span>Energy</span></div></div>}
    {item.accent === "trust" && <div className="db-trust-art"><strong>Certifications &amp; Standards</strong><div><span>ISO<br/>9001</span><span>ISO<br/>14001</span><span>CE</span><span>RoHS</span></div></div>}
    {item.accent === "lead" && <div className="db-lead-art"><strong>Request a Quote</strong><span>Product / Service</span><span>Quantity</span><b>Submit Enquiry</b></div>}
    {!["industrial","capabilities","product","industries","trust","lead"].includes(item.accent) && <div className="db-generic-art"><item.icon size={40}/><strong>{item.title}</strong></div>}
  </div>;
}

function PreviewSiteHeader({ item }: { item: BlockRecord }) {
  return <div className="db-site-header"><div className="db-site-logo"><span/> <strong>{item.industry === "Manufacturing" ? "PRECISION INDUSTRIES" : item.industry.toUpperCase()}</strong></div><nav data-typography-role="navigation-text"><span>Home</span><span>Products</span><span>Capabilities</span><span>About</span><span>Contact</span></nav><span className="db-site-cta">Get a Quote</span></div>;
}

function HeroPreview({ item, content }: { item: BlockRecord; content: BlockContent }) {
  return <section className={"db-hero-preview "+item.accent}>
    <div className="db-hero-overlay"/>
    <div className="db-hero-copy"><span data-typography-role="eyebrow" className="db-hero-kicker">{item.industry} · {item.category}</span><Typography variant="section-title" as="h2">{content.heading}</Typography><Typography variant="body-small" as="p">{content.subHeading}</Typography><span data-typography-role="button-label" className="db-hero-button">{content.primaryButtonText} <ArrowRight size={14}/></span></div>
    <div className="db-hero-visual"><Factory size={viewportIconSize(item.industry)}/><span>PRECISION<br/>ENGINEERING</span></div>
  </section>;
}

function viewportIconSize(industry: Industry) { return industry === "Manufacturing" ? 88 : 68; }

function FullPageSections({ item }: { item: BlockRecord }) {
  const cards = item.industry === "Manufacturing"
    ? ["CNC Machining", "Fabrication", "Assembly"]
    : item.industry === "Education" ? ["Programmes", "Faculty", "Admissions"]
    : item.industry === "Hospitality" ? ["Rooms", "Facilities", "Experiences"]
    : item.industry === "Retail / Grocery" ? ["Categories", "Offers", "Best Sellers"]
    : ["Discover", "Explore", "Connect"];
  const heading = item.industry === "Manufacturing" ? "Capabilities built around your needs"
    : item.industry === "Education" ? "Learning built around your ambitions"
    : item.industry === "Hospitality" ? "Experiences designed around you"
    : item.industry === "Retail / Grocery" ? "Discover products for everyday living"
    : "Solutions designed around your needs";
  return <>
    <section className="db-full-section"><div><Typography variant="eyebrow">WHAT WE DO</Typography><Typography variant="section-title" as="h2">{heading}</Typography><Typography variant="body-small">A connected set of services, expertise and quality processes for every project.</Typography></div><div className="db-capability-grid">{cards.map((card,index)=><article key={card}><span data-typography-role="badge-label">{index+1}</span><Typography variant="card-title">{card}</Typography><Typography variant="body-small">Designed for reliable outcomes and consistent quality.</Typography></article>)}</div></section>
    <section className="db-full-product"><div><Typography variant="eyebrow">FEATURED SOLUTIONS</Typography><Typography variant="section-title" as="h2">{item.industry === "Manufacturing" ? "Precision components for demanding applications" : "Explore our featured solutions"}</Typography><Typography variant="body-small">Explore products and capabilities backed by a quality-first process.</Typography></div><div className="db-product-illustration"><Box size={70}/></div></section>
    <section className="db-full-cta"><Typography variant="section-title" as="h2">{item.industry === "Manufacturing" ? "Have a project in mind?" : "Ready to take the next step?"}</Typography><Typography variant="body-small">Talk to our team about your requirements.</Typography><span data-typography-role="button-label">Start an Enquiry <ArrowRight size={14}/></span></section>
    <footer className="db-site-footer" data-typography-role="caption"><strong>{item.industry.toUpperCase()}</strong><span>Overview · Solutions · About · Contact</span></footer>
  </>;
}

function InspectorDetails({ item }: { item: BlockRecord }) {
  return <div className="db-inspector-panel"><Typography variant="section-title" as="h2">{item.name}</Typography><Typography variant="body-small">{item.description}</Typography><dl><dt>Industry profile</dt><dd>{item.industry}</dd><dt>Industry profile ID</dt><dd>{item.industryProfileId}</dd><dt>Variant key</dt><dd>{item.variantKey}</dd><dt>Variant label</dt><dd>{item.variantLabel}</dd><dt>Variant type</dt><dd>{item.variantKind}</dd><dt>Use cases</dt><dd>{item.useCases.join(", ")}</dd><dt>Audience</dt><dd>{item.audience}</dd><dt>Business goal</dt><dd>{item.businessGoal}</dd><dt>Category</dt><dd>{item.category}</dd><dt>Stable sample key</dt><dd>{item.id}</dd><dt>Content schema</dt><dd>{item.contentSchemaStatus}</dd><dt>Composition dependencies</dt><dd>{item.dependencyStatus}</dd><dt>Compatibility</dt><dd>{item.compatibilityStatus}</dd><dt>Responsive contract</dt><dd>{item.responsiveStatus}</dd><dt>Lifecycle</dt><dd>Illustrative sample · not published</dd></dl><div className="db-editor-note"><ShieldCheck size={15}/><Typography variant="body-small">This is a visual-first sample record. Canonical ownership, immutable versions and publication are not connected yet.</Typography></div></div>;
}

function InspectorPlaceholder({ title, message }: { title: string; message: string }) {
  return <div className="db-inspector-panel"><Typography variant="section-title" as="h2">{title}</Typography><Typography variant="body-small">{message}</Typography></div>;
}
