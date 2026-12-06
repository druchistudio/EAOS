import { useSyncExternalStore } from "react";
import {
  STUDIO_RELEASE,
  getRegisteredStatusItems,
  subscribeStatusItems,
  type StatusItem
} from "./admin-preferences";
import { useAdminLayout } from "./admin-layout-context";

export function AdminStatusBar() {
  const layout = useAdminLayout();
  const registered = useSyncExternalStore(subscribeStatusItems, getRegisteredStatusItems, getRegisteredStatusItems);
  const items: StatusItem[] = [
    { id: "workspace", section: "left", label: "DruChi Studio" },
    { id: "page", section: "left", label: layout.section },
    { id: "environment", section: "middle", label: "Development" },
    { id: "persistence", section: "right", label: layout.saved ? "Saved in this browser" : "Theme tokens are stored in this browser" },
    { id: "version", section: "right", label: `v${STUDIO_RELEASE}` },
    ...registered
  ];
  return (
    <footer className="admin-status-bar" data-region="statusbar">
      {(["left", "middle", "right"] as const).map((section) => (
        <div key={section} className={`admin-status-section ${section}`}>
          {items.filter((item) => item.section === section).map((item) => (
            <span key={item.id} title={item.label}>{item.label}</span>
          ))}
        </div>
      ))}
    </footer>
  );
}
