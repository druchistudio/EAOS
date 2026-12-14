import { InstanceDatabaseSet, type InstanceBinding } from "./instanceDatabase";

let bound: InstanceDatabaseSet | null = null;

export function bindLocalInstances(databases: InstanceDatabaseSet): void {
  bound = databases;
}

export function authenticationFromFailure(code: string): "restricted" | "rejected" | null {
  if (code === "password-change-required") return "restricted";
  if (code === "invalid-session" || code === "account-inactive" || code === "session-expired" || code === "account-locked")
    return "rejected";
  return null;
}

export function reconcileAuthentication(databases: InstanceDatabaseSet, instanceId: string, code: string): boolean {
  const next = authenticationFromFailure(code);
  if (!next) return false;
  databases.reconcile(instanceId, next);
  return true;
}

export function reconcileBoundInstance(instanceId: string, code: string): void {
  if (!bound || !hasInstance(bound, instanceId)) return;
  reconcileAuthentication(bound, instanceId, code);
}

export function grantVerifiedAccess(databases: InstanceDatabaseSet, binding: InstanceBinding): void {
  databases.open(binding);
  databases.setAuthentication(binding.instanceId, "access");
}

export function instanceIdFromRuntimePath(path: string): string | null {
  const match = /\/instances\/([^/?]+)/.exec(path);
  return match?.[1] ?? null;
}

function hasInstance(databases: InstanceDatabaseSet, instanceId: string): boolean {
  try {
    databases.cursor(instanceId);
    return true;
  } catch {
    return false;
  }
}
