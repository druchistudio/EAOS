import { ChevronDown, CircleHelp } from "lucide-react";
import { useAdminLayout } from "./admin-layout-context";

export function AdminSidebar() {
  const layout = useAdminLayout();
  return (
    <aside className={`sidebar ${layout.collapsed ? "collapsed" : ""}`} data-region="sidebar">
      <div className="brand">
        <div className="brand-mark">D</div>
        {!layout.collapsed && (
          <div>
            <strong>DruChi</strong>
            <span>STUDIO</span>
          </div>
        )}
      </div>
      <div className="workspace-switch">
        <div className="workspace-icon">E</div>
        {!layout.collapsed && (
          <>
            <div className="workspace-copy">
              <strong>EAOS Workspace</strong>
              <span>Development</span>
            </div>
            <ChevronDown size={15} />
          </>
        )}
      </div>
      <div className="sidebar-scroll" data-region="sidebar-scroll" tabIndex={0} aria-label="Workspace navigation">
        {layout.groups.map((group) => (
          <div key={group.label}>
            <div className="nav-label">{!layout.collapsed && group.label}</div>
            <nav aria-label={group.label}>
              {group.items.map((item) => (
                <button
                  key={item.id}
                  type="button"
                  className={layout.section === item.id ? "active" : ""}
                  aria-label={item.label}
                  aria-current={layout.section === item.id ? "page" : undefined}
                  onClick={() => {
                    layout.onNavigate(item.id);
                    layout.closeMobileNav();
                  }}
                >
                  {item.icon}
                  {!layout.collapsed && item.label}
                </button>
              ))}
            </nav>
          </div>
        ))}
      </div>
      <div className="sidebar-bottom">
        <button type="button" aria-label="Help & Documentation">
          <CircleHelp size={18} />
          {!layout.collapsed && "Help & Documentation"}
        </button>
        <div className="profile">
          <div className="avatar">EA</div>
          {!layout.collapsed && (
            <div>
              <strong>EAOS Admin</strong>
              <span>Workspace owner</span>
            </div>
          )}
        </div>
      </div>
    </aside>
  );
}
