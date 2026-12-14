import { NavigationMenu } from "@eaos/ui/navigation";

/** Dashboard entry used before runtime metadata replaces the hosted menu. */
export function ApplicationHomeMenu({
  href,
  navigate,
  active
}: {
  href: string;
  navigate: (path: string) => void;
  active: boolean;
}) {
  return (
    <NavigationMenu
      label="Application menu"
      activeId={active ? "dashboard" : undefined}
      groups={[{
        id: "home",
        label: "Home",
        items: [{ id: "dashboard", label: "Dashboard", path: href, icon: <DashboardIcon /> }]
      }]}
      onSelect={(item) => { if (item.path) navigate(item.path); }}
    />
  );
}

function DashboardIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M4 10.5 12 4l8 6.5V20a1 1 0 0 1-1 1h-5v-6H10v6H5a1 1 0 0 1-1-1z" />
    </svg>
  );
}
