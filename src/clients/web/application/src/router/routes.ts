import { isStableIdentifier, isTenantApplicationCode, type TenantApplicationCode } from "../application-context/contracts";

export type AppRoute =
  | { readonly kind: "launcher" }
  | { readonly kind: "application"; readonly applicationCode: TenantApplicationCode }
  | { readonly kind: "instance"; readonly applicationCode: TenantApplicationCode; readonly instanceId: string }
  | { readonly kind: "not-found"; readonly path: string };

export function normalizePath(input: string): string {
  const withoutQuery = input.split("?")[0]?.split("#")[0] ?? "/";
  if (withoutQuery === "") return "/";
  const withSlash = withoutQuery.startsWith("/") ? withoutQuery : `/${withoutQuery}`;
  if (withSlash.length > 1 && withSlash.endsWith("/")) return withSlash.slice(0, -1);
  return withSlash;
}

export function matchRoute(pathname: string): AppRoute {
  const path = normalizePath(pathname);
  if (path === "/") return { kind: "launcher" };
  const parts = path.split("/").filter((part) => part.length > 0);
  if (parts[0] !== "applications" || parts.length < 2 || parts.length > 4) {
    return { kind: "not-found", path };
  }
  const code = parts[1] ?? "";
  if (!isTenantApplicationCode(code)) return { kind: "not-found", path };
  if (parts.length === 2) return { kind: "application", applicationCode: code };
  if (parts.length === 4 && parts[2] === "instances" && isStableIdentifier(parts[3] ?? "")) {
    return { kind: "instance", applicationCode: code, instanceId: parts[3] ?? "" };
  }
  return { kind: "not-found", path };
}

export function applicationPath(applicationCode: TenantApplicationCode): string {
  return `/applications/${applicationCode}`;
}

export function instancePath(applicationCode: TenantApplicationCode, instanceId: string): string {
  return `/applications/${applicationCode}/instances/${instanceId}`;
}
