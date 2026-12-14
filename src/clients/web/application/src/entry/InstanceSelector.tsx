import { Button } from "@eaos/ui";
import type { WorkspaceDiscovery, WorkspaceInstance } from "./discoveryApi";
import { availabilityLabel } from "./productIdentity";

export function InstanceSelector({
  productName,
  discovery,
  busyInstanceId,
  onOpen
}: {
  productName: string;
  discovery: WorkspaceDiscovery;
  busyInstanceId?: string | null;
  onOpen: (instance: WorkspaceInstance) => void;
}) {
  const instances = discovery.organizations.flatMap((organization) => organization.instances);
  return (
    <section className="workspace-frame" aria-labelledby="workspace-title">
      <div className="entry-copy">
        <p className="entry-kicker">{productName}</p>
        <h1 id="workspace-title">{productName} — Select Workspace</h1>
        <p>Choose the organization workspace you want to open.</p>
      </div>
      {instances.length === 0 ? (
        <p className="notice" role="status">No authorized workspaces are available for this application. Register or ask an administrator for access.</p>
      ) : (
        <div className="workspace-list">
          {discovery.organizations.map((organization) => (
            <div key={organization.tenantId} className="workspace-group">
              <h2>{organization.organizationName}</h2>
              <ul>
                {organization.instances.map((instance) => (
                  <li key={instance.instanceId} className="workspace-card">
                    <div>
                      <strong>{instance.displayName}</strong>
                      <p className="workspace-meta">
                        <span>{instance.code}</span>
                        <span>{instance.applicationName}</span>
                        <span className={`status-pill status-${instance.availability}`}>{availabilityLabel(instance.availability)}</span>
                      </p>
                    </div>
                    <Button
                      type="button"
                      disabled={!instance.canOpen || busyInstanceId === instance.instanceId}
                      onClick={() => onOpen(instance)}
                    >
                      {busyInstanceId === instance.instanceId ? "Opening…" : "Open"}
                    </Button>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </div>
      )}
    </section>
  );
}
