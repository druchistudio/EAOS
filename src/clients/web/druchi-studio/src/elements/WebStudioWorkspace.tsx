import { useState } from "react";
import { Blocks, Box, ChevronRight, Component, FileStack, Grid2X2, Home, Layers3, PanelsTopLeft, Type, WandSparkles } from "lucide-react";
import DruChiElementsLibrary from "./DruChiElementsLibrary";
import DruChiBlocksLibrary from "./DruChiBlocksLibrary";
import { AdminExperienceScreen } from "../admin-experience/AdminExperienceScreens";
import "./web-studio-workspace.css";

type Destination = "components" | "element-catalogue" | "typography" | "foundations" | "patterns" | "blocks" | "block-catalogue" | "sections" | "page-templates" | "website-templates" | "block-builder" | "section-builder" | "page-template-builder" | "website-template-builder";

const destinations: { id: Destination; label: string; icon: typeof Blocks; group: "VISUAL LIBRARIES" | "VISUAL BUILDERS"; available: boolean }[] = [
  { id: "components", label: "Components", icon: Component, group: "VISUAL LIBRARIES", available: true },
  { id: "element-catalogue", label: "Element Catalogue", icon: Box, group: "VISUAL LIBRARIES", available: true },
  { id: "typography", label: "Typography", icon: Type, group: "VISUAL LIBRARIES", available: true },
  { id: "foundations", label: "Foundations", icon: Layers3, group: "VISUAL LIBRARIES", available: true },
  { id: "patterns", label: "Patterns", icon: Grid2X2, group: "VISUAL LIBRARIES", available: true },
   { id: "blocks", label: "Blocks Preview", icon: Blocks, group: "VISUAL LIBRARIES", available: true },
  { id: "block-catalogue", label: "Blocks Library", icon: Box, group: "VISUAL LIBRARIES", available: true },
  { id: "sections", label: "Sections Library", icon: Layers3, group: "VISUAL LIBRARIES", available: true },
  { id: "page-templates", label: "Page Templates Library", icon: FileStack, group: "VISUAL LIBRARIES", available: true },
  { id: "website-templates", label: "Website Templates Library", icon: PanelsTopLeft, group: "VISUAL LIBRARIES", available: true },
  { id: "block-builder", label: "Block Builder", icon: WandSparkles, group: "VISUAL BUILDERS", available: false },
  { id: "section-builder", label: "Section Builder", icon: WandSparkles, group: "VISUAL BUILDERS", available: false },
  { id: "page-template-builder", label: "Page Template Builder", icon: WandSparkles, group: "VISUAL BUILDERS", available: false },
  { id: "website-template-builder", label: "Website Template Builder", icon: WandSparkles, group: "VISUAL BUILDERS", available: false }
];

export default function WebStudioWorkspace({ initialArea = "components" }: { initialArea?: Destination }) {
  const [active, setActive] = useState<Destination>(initialArea);
  return <main className="ws-workspace">
    <header className="ws-topbar">
      <div className="ws-brand"><span className="ws-brand-mark"><Blocks size={19}/></span><strong>Web Studio</strong></div>
      <a className="ws-home-link" href="/admin" aria-label="Return to Main Admin" title="Return to Main Admin"><Home size={16}/><span>Home</span></a>
      <div className="ws-breadcrumb"><span>DruChi Studio</span><ChevronRight size={14}/><strong>{destinations.find(item => item.id === active)?.label}</strong></div>
      <span className="ws-governed">EAOS governed workspace</span>
    </header>
    <div className="ws-body">
      <aside className="ws-sidebar" aria-label="Web Studio navigation">
        {(["VISUAL LIBRARIES", "VISUAL BUILDERS"] as const).map(group => <section className="ws-nav-group" key={group}>
          <h2>{group}</h2>
          {destinations.filter(item => item.group === group).map(item => {
            const Icon = item.icon;
            return <button key={item.id} type="button" className={"ws-nav-item" + (active === item.id ? " active" : "") + (!item.available ? " planned" : "")} aria-current={active === item.id ? "page" : undefined} disabled={!item.available} onClick={() => setActive(item.id)}>
              <Icon size={17}/><span>{item.label}</span>{!item.available && <small>Planned</small>}
            </button>;
          })}
        </section>)}
      </aside>
      <section className="ws-content" aria-label="Web Studio workspace">
        {active === "blocks" ? <DruChiBlocksLibrary onManageCatalogue={() => setActive("block-catalogue")}/> : active === "element-catalogue" ? <AdminExperienceScreen section="Element Catalogue" surface="studio-library"/> : active === "block-catalogue" ? <AdminExperienceScreen section="Block Catalogue" surface="studio-library"/> : active === "sections" ? <AdminExperienceScreen section="Section Catalogue" surface="studio-library"/> : active === "page-templates" ? <AdminExperienceScreen section="Page Template Catalogue" surface="studio-library"/> : active === "website-templates" ? <AdminExperienceScreen section="Website Template Catalogue" surface="studio-library"/> : active === "components" || active === "typography" || active === "foundations" || active === "patterns" ? <DruChiElementsLibrary initialArea={active}/> : <div/>}
      </section>
    </div>
  </main>;
}
