import { useState } from "react";
import { BookOpen, Blocks, Box, ChevronRight, Code2, Component, FileStack, Grid2X2, Home, Layers3, PanelsTopLeft, Type } from "lucide-react";
import DruChiElementsLibrary from "./DruChiElementsLibrary";
import DruChiBlocksLibrary from "./DruChiBlocksLibrary";
import { AdminExperienceScreen } from "../admin-experience/AdminExperienceScreens";
import "./web-studio-workspace.css";

type Destination = "components" | "element-catalogue" | "typography" | "foundations" | "patterns" | "guidelines" | "api" | "blocks" | "block-catalogue" | "sections" | "page-templates" | "website-templates";

const destinations: { id: Destination; label: string; icon: typeof Blocks; group: "LIBRARY" | "RESOURCES" | "WEBSITE COMPOSITION"; available: boolean }[] = [
  { id: "components", label: "Components", icon: Component, group: "LIBRARY", available: true },
  { id: "element-catalogue", label: "Element Catalogue", icon: Box, group: "LIBRARY", available: true },
  { id: "typography", label: "Typography", icon: Type, group: "LIBRARY", available: true },
  { id: "foundations", label: "Foundations", icon: Layers3, group: "LIBRARY", available: true },
  { id: "patterns", label: "Patterns", icon: Grid2X2, group: "LIBRARY", available: true },
  { id: "guidelines", label: "Guidelines", icon: BookOpen, group: "RESOURCES", available: true },
  { id: "api", label: "API Reference", icon: Code2, group: "RESOURCES", available: true },
  { id: "blocks", label: "Blocks Preview", icon: Blocks, group: "WEBSITE COMPOSITION", available: true },
  { id: "block-catalogue", label: "Block Catalogue", icon: Box, group: "WEBSITE COMPOSITION", available: true },
  { id: "sections", label: "Sections", icon: Layers3, group: "WEBSITE COMPOSITION", available: true },
  { id: "page-templates", label: "Page Templates", icon: FileStack, group: "WEBSITE COMPOSITION", available: true },
  { id: "website-templates", label: "Website Templates", icon: PanelsTopLeft, group: "WEBSITE COMPOSITION", available: true }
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
        {(["LIBRARY", "RESOURCES", "WEBSITE COMPOSITION"] as const).map(group => <section className="ws-nav-group" key={group}>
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
        {active === "blocks" ? <DruChiBlocksLibrary onManageCatalogue={() => setActive("block-catalogue")}/> : active === "element-catalogue" ? <AdminExperienceScreen section="Element Catalogue" surface="studio-library"/> : active === "block-catalogue" ? <AdminExperienceScreen section="Block Catalogue" surface="studio-library"/> : active === "sections" ? <AdminExperienceScreen section="Section Catalogue" surface="studio-library"/> : active === "page-templates" ? <AdminExperienceScreen section="Page Template Catalogue" surface="studio-library"/> : active === "website-templates" ? <AdminExperienceScreen section="Website Template Catalogue" surface="studio-library"/> : active === "components" || active === "typography" || active === "foundations" || active === "patterns" || active === "guidelines" || active === "api" ? <DruChiElementsLibrary initialArea={active}/> : <div/>}
      </section>
    </div>
  </main>;
}
