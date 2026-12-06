import { Bell, PanelLeft, PanelLeftClose, PanelRight, Search } from "lucide-react";
import { useAdminLayout } from "./admin-layout-context";

export function AdminTopBar() {
  const layout = useAdminLayout();
  const navigationLabel = layout.compact
    ? layout.mobileNavOpen ? "Close navigation" : "Open navigation"
    : layout.collapsed ? "Expand navigation" : "Collapse navigation";
  const navigationExpanded = layout.compact ? layout.mobileNavOpen : !layout.collapsed;
  return (
    <header className="topbar admin-topbar" data-region="topbar">
      <button
        type="button"
        className="icon-btn"
        aria-label={navigationLabel}
        aria-expanded={navigationExpanded}
        onClick={layout.toggleNavigation}
      >
        {layout.collapsed ? <PanelLeft size={18} /> : <PanelLeftClose size={18} />}
      </button>
      <div className="breadcrumbs">
        <span>EAOS</span>
        <b>/</b>
        <strong>{layout.section}</strong>
      </div>
      <div className="top-actions">
        <div className="search-global" title="Search anything" aria-label="Search anything">
          <Search size={15} />
          <span title="Search anything">Search anything</span>
          <kbd>Ctrl K</kbd>
        </div>
        <button type="button" className="icon-btn" aria-label="Notifications">
          <Bell size={18} />
        </button>
        <button
          ref={layout.infoToggleRef}
          type="button"
          className="icon-btn"
          aria-label="Info panel"
          aria-pressed={layout.infoOpen}
          aria-expanded={layout.infoOpen}
          aria-controls="admin-info-panel"
          onClick={layout.toggleInfo}
        >
          <PanelRight size={18} />
        </button>
        <div className="top-avatar" aria-hidden="true">EA</div>
      </div>
    </header>
  );
}
