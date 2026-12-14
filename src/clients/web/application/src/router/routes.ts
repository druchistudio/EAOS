import { isStableIdentifier, isTenantApplicationCode, type TenantApplicationCode } from "../application-context/contracts";

export type AppRoute =
  | { readonly kind: "entry" }
  | { readonly kind: "host-runtime"; readonly entityKey: string | null; readonly operation: "list" | "create" | "edit" | "view"; readonly recordId?: string }
  | { readonly kind: "onboarding" }
  | { readonly kind: "application"; readonly applicationCode: TenantApplicationCode }
  | { readonly kind: "instance"; readonly applicationCode: TenantApplicationCode; readonly instanceId: string }
  | { readonly kind: "launch"; readonly applicationCode: TenantApplicationCode; readonly instanceId: string }
  | { readonly kind: "workspace"; readonly applicationCode: TenantApplicationCode; readonly instanceId: string }
  | { readonly kind: "commerce"; readonly applicationCode: "commerce"; readonly instanceId: string; readonly section: CommerceSection }
  | { readonly kind: "runtime"; readonly applicationCode: TenantApplicationCode; readonly instanceId: string; readonly entityKey: string | null; readonly operation: "list" | "create" | "edit" | "view"; readonly recordId?: string }
  | { readonly kind: "not-found"; readonly path: string };

export const commerceSections = ["products", "categories", "brands", "units", "attributes", "inventory", "adjustments", "transfers", "reports"] as const;
export type CommerceSection = (typeof commerceSections)[number];

function isCommerceSection(value: string): value is CommerceSection {
  return (commerceSections as readonly string[]).includes(value);
}

export function normalizePath(input: string): string {
  const withoutQuery = input.split("?")[0]?.split("#")[0] ?? "/";
  if (withoutQuery === "") return "/";
  const withSlash = withoutQuery.startsWith("/") ? withoutQuery : `/${withoutQuery}`;
  if (withSlash.length > 1 && withSlash.endsWith("/")) return withSlash.slice(0, -1);
  return withSlash;
}

export function matchRoute(pathname: string): AppRoute {
  const path = normalizePath(pathname);
  if (path === "/") return { kind: "entry" };
  if (path === "/onboarding") return { kind: "onboarding" };
  const parts = path.split("/").filter((part) => part.length > 0);
  if (parts[0] === "app") {
    if (parts.length === 1) return { kind: "host-runtime", entityKey: null, operation: "list" };
    const entityKey = parts[1] ?? "";
    if (!isStableIdentifier(entityKey)) return { kind: "not-found", path };
    if (parts.length === 2) return { kind: "host-runtime", entityKey, operation: "list" };
    const operation = parts[2] ?? "";
    if (parts.length === 3 && operation === "create") return { kind: "host-runtime", entityKey, operation: "create" };
    if (parts.length === 4 && (operation === "edit" || operation === "view") && isStableIdentifier(parts[3] ?? "")) {
      return { kind: "host-runtime", entityKey, operation, recordId: parts[3] };
    }
    return { kind: "not-found", path };
  }
  if (parts[0] !== "applications" || parts.length < 2 || parts.length > 8) {
    return { kind: "not-found", path };
  }
  const code = parts[1] ?? "";
  if (!isTenantApplicationCode(code)) return { kind: "not-found", path };
  if (parts.length === 2) return { kind: "application", applicationCode: code };
  if (parts.length === 4 && parts[2] === "instances" && isStableIdentifier(parts[3] ?? "")) {
    return { kind: "instance", applicationCode: code, instanceId: parts[3] ?? "" };
  }
  if (parts.length === 5 && parts[2] === "instances" && parts[4] === "workspace" && isStableIdentifier(parts[3] ?? "")) {
    return { kind: "workspace", applicationCode: code, instanceId: parts[3] ?? "" };
  }
  if (parts.length === 5 && parts[2] === "instances" && parts[4] === "launch" && isStableIdentifier(parts[3] ?? "")) {
    return { kind: "launch", applicationCode: code, instanceId: parts[3] ?? "" };
  }
  if (parts.length === 6 && code === "commerce" && parts[2] === "instances" && parts[4] === "commerce" && isStableIdentifier(parts[3] ?? "") && isCommerceSection(parts[5] ?? "")) {
    return { kind: "commerce", applicationCode: "commerce", instanceId: parts[3] ?? "", section: parts[5] as CommerceSection };
  }
  if (parts[2] === "instances" && parts[4] === "app" && isStableIdentifier(parts[3] ?? "")) {
    const entityKey = parts[5] ?? "";
    if (parts.length === 5) return { kind: "runtime", applicationCode: code, instanceId: parts[3] ?? "", entityKey: null, operation: "list" };
    if (!isStableIdentifier(entityKey)) return { kind: "not-found", path };
    if (parts.length === 6) return { kind: "runtime", applicationCode: code, instanceId: parts[3] ?? "", entityKey, operation: "list" };
    const operation = parts[6] ?? "";
    if (parts.length === 7 && operation === "create") return { kind: "runtime", applicationCode: code, instanceId: parts[3] ?? "", entityKey, operation: "create" };
    if (parts.length === 8 && (operation === "edit" || operation === "view") && isStableIdentifier(parts[7] ?? "")) {
      return { kind: "runtime", applicationCode: code, instanceId: parts[3] ?? "", entityKey, operation, recordId: parts[7] };
    }
  }
  return { kind: "not-found", path };
}

export function applicationPath(applicationCode: TenantApplicationCode): string {
  return `/applications/${applicationCode}`;
}

export function instancePath(applicationCode: TenantApplicationCode, instanceId: string): string {
  return `/applications/${applicationCode}/instances/${instanceId}`;
}

export function workspacePath(applicationCode: TenantApplicationCode, instanceId: string): string {
  return `/applications/${applicationCode}/instances/${instanceId}/workspace`;
}

export function launchPath(applicationCode: TenantApplicationCode, instanceId: string): string {
  return `/applications/${applicationCode}/instances/${instanceId}/launch`;
}

export function commercePath(instanceId: string, section: CommerceSection): string {
  return `/applications/commerce/instances/${instanceId}/commerce/${section}`;
}

export function hostRuntimePath(entityKey?: string, operation?: "create" | "edit" | "view", recordId?: string): string {
  if (!entityKey) return "/app";
  if (!operation) return `/app/${entityKey}`;
  if (operation === "create") return `/app/${entityKey}/create`;
  return `/app/${entityKey}/${operation}/${recordId ?? ""}`;
}

export function runtimePath(applicationCode: TenantApplicationCode, instanceId: string, entityKey?: string, operation?: "create" | "edit" | "view", recordId?: string): string {
  const base = `/applications/${applicationCode}/instances/${instanceId}/app`;
  if (!entityKey) return base;
  if (!operation) return `${base}/${entityKey}`;
  if (operation === "create") return `${base}/${entityKey}/create`;
  return `${base}/${entityKey}/${operation}/${recordId ?? ""}`;
}
