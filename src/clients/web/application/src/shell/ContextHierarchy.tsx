import type { ActiveApplicationContext } from "../application-context/contracts";

export function ContextHierarchy({ context }: { context: ActiveApplicationContext }) {
  const firm = context.firm === null ? "Not selected" : context.firm.name;
  const instance = context.instance === null ? "Not selected" : context.instance.label;
  return (
    <ol className="context-hierarchy" aria-label="Active application context">
      <li data-context-level="tenant">
        <span>Tenant</span>
        <strong>{context.tenant.displayName}</strong>
        <small>{context.tenant.id} · Development fixture</small>
      </li>
      <li data-context-level="application">
        <span>Application</span>
        <strong>{context.application === null ? "Not selected" : context.application.name}</strong>
      </li>
      <li data-context-level="firm">
        <span>Business / Firm</span>
        <strong>{firm}</strong>
        {context.firm ? <small>{context.firm.id}</small> : null}
      </li>
      <li data-context-level="instance">
        <span>Application instance</span>
        <strong>{instance}</strong>
        {context.instance ? <small>{context.instance.instanceId} · {context.instance.databaseIsolation}</small> : null}
      </li>
    </ol>
  );
}
