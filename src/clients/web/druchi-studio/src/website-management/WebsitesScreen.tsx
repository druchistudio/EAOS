import { Blocks, Component, FileStack, Globe2, Layers3, ShieldCheck, Workflow } from "lucide-react";

const authoringAreas = [
  { title: "Blocks", description: "Reusable, governed content and interface building blocks.", icon: Blocks },
  { title: "Sections", description: "Composable section definitions assembled from approved blocks.", icon: Component },
  { title: "Page templates", description: "Versioned page structures assembled from reusable sections.", icon: FileStack },
  { title: "Website templates", description: "Complete, application-eligible website experiences built from page templates.", icon: Globe2 }
];

export function WebsitesScreen() {
  return (
    <main className="website-platform">
      <div className="page-heading">
        <div><div className="eyebrow">DRUCHI STUDIO · WEBSITE PLATFORM</div><h1>Website platform</h1><p>Manage centrally authored website assets and the tenant publishing lifecycle. Website design assets are governed by EAOS; tenants select templates and manage their own content.</p></div>
      </div>
      <section className="panel website-platform-section">
        <div className="panel-head"><div><h3>EAOS template authoring</h3><p>Restricted to authorised EAOS employees. These assets are reusable across eligible application instances.</p></div><ShieldCheck size={21}/></div>
        <div className="website-platform-grid">
          {authoringAreas.map(({ title, description, icon: Icon }) => <article className="website-platform-card" key={title}><span className="website-platform-icon"><Icon size={21}/></span><h4>{title}</h4><p>{description}</p><span className="website-platform-status">Authoring capability · implementation pending</span></article>)}
        </div>
        <p className="website-platform-note">Template authoring, versioning, review and publication belong to the EAOS-controlled catalogue. Tenant users must never create or modify these shared definitions.</p>
      </section>
      <section className="panel website-platform-section">
        <div className="panel-head"><div><h3>Tenant website lifecycle</h3><p>Website setup is part of the already-provisioned application instance—not a second tenant or website provisioning workflow.</p></div><Workflow size={21}/></div>
        <ol className="website-platform-lifecycle">
          <li><strong>Standard EAOS onboarding</strong><span>Tenant, subscription, application instance and tenant database are provisioned through the common EAOS process.</span></li>
          <li><strong>Select a published website template</strong><span>The tenant administrator chooses from templates published for the current application and allowed by its subscription.</span></li>
          <li><strong>Edit tenant content</strong><span>The tenant customises content and media without changing the centrally published template version.</span></li>
          <li><strong>Preview and publish</strong><span>Content revisions are reviewed and published through the Studio publishing workflow.</span></li>
          <li><strong>Connect a domain</strong><span>The website is served through its assigned subdomain or a verified public domain.</span></li>
        </ol>
        <div className="website-platform-note">Tenant template selection and website content management will resolve the current tenant and application instance from the authenticated EAOS session. No manual instance ID, application code or database input is accepted from the tenant.</div>
      </section>
      <section className="panel website-platform-section">
        <div className="panel-head"><div><h3>Public website delivery</h3><p>Published content only. Drafts and unpublished revisions are never served to public visitors.</p></div><Globe2 size={21}/></div>
        <div className="website-platform-delivery">
          <div><strong>Incoming host</strong><span>Tenant subdomain or verified public domain</span></div>
          <div><strong>EAOS Core resolution</strong><span>Resolve host → tenant → application instance and trusted database</span></div>
          <div><strong>DruChi Studio runtime</strong><span>Load the immutable published website revision from that tenant database</span></div>
          <div><strong>Public response</strong><span>Render the published page using its approved template and tenant content</span></div>
        </div>
      </section>
      <section className="panel website-platform-section website-platform-studio-site">
        <div className="panel-head"><div><h3>DruChi Studio public website</h3><p>The Studio product website will use the same template-driven lifecycle as every other EAOS application.</p></div><Layers3 size={21}/></div>
        <p>The current static landing page remains a temporary fallback during builder and template-catalogue development. Once an authorised EAOS employee selects and publishes a website template for the EAOS-owned DruChi Studio application instance, the public root will render that published website. No separate hard-coded publishing path will be introduced.</p>
      </section>
    </main>
  );
}
