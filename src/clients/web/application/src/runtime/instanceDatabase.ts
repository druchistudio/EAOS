export interface PendingCommand {
  commandId: string;
  userId: string;
  payload: string;
}

export interface InstanceBinding {
  tenantId: string;
  applicationCode: string;
  instanceId: string;
}

export const localSchemaVersion = 1;

export type LocalAuthentication = "anonymous" | "access" | "restricted";

export interface LocalInstanceState {
  binding: InstanceBinding;
  schemaVersion: number;
  cursor: string;
  pending: PendingCommand[];
  authentication: LocalAuthentication;
}

const instancePattern = /^[a-z0-9][a-z0-9-]{2,63}$/;

export function assertInstanceId(instanceId: string): void {
  if (!instancePattern.test(instanceId))
    throw new Error("The local database name must come from a validated instance id.");
}

export class InstanceDatabaseSet {
  private readonly databases = new Map<string, LocalInstanceState>();

  open(binding: InstanceBinding): LocalInstanceState {
    assertInstanceId(binding.instanceId);
    const existing = this.databases.get(binding.instanceId);
    if (!existing) {
      const created: LocalInstanceState = { binding: { ...binding }, schemaVersion: localSchemaVersion, cursor: "", pending: [], authentication: "anonymous" };
      this.databases.set(binding.instanceId, created);
      return created;
    }

    if (existing.schemaVersion !== localSchemaVersion)
      throw new Error("This local database schema does not match this application.");
    if (existing.binding.tenantId !== binding.tenantId || existing.binding.applicationCode !== binding.applicationCode || existing.binding.instanceId !== binding.instanceId)
      throw new Error("This local database belongs to a different application instance.");
    return existing;
  }

  setAuthentication(instanceId: string, authentication: LocalAuthentication): void {
    this.require(instanceId).authentication = authentication;
  }

  reconcile(instanceId: string, server: "access" | "restricted" | "rejected"): void {
    this.setAuthentication(instanceId, server === "rejected" ? "anonymous" : server);
  }

  enqueue(instanceId: string, command: PendingCommand): void {
    const database = this.require(instanceId);
    if (database.authentication !== "access")
      throw new Error("Protected offline work is blocked until this instance has a valid session.");
    database.pending.push({ ...command });
  }

  pending(instanceId: string): readonly PendingCommand[] {
    return this.require(instanceId).pending.map(command => ({ ...command }));
  }

  setCursor(instanceId: string, cursor: string): void {
    this.require(instanceId).cursor = cursor;
  }

  cursor(instanceId: string): string {
    return this.require(instanceId).cursor;
  }

  switchTo(binding: InstanceBinding): LocalInstanceState {
    return this.open(binding);
  }

  private require(instanceId: string): LocalInstanceState {
    const database = this.databases.get(instanceId);
    if (!database)
      throw new Error("This application instance has no local database.");
    return database;
  }
}

export class DesktopWindows {
  private readonly windows = new Map<string, string>();
  private readonly workers = new Map<string, string>();

  open(windowId: string, instanceId: string): void {
    const existing = this.windows.get(windowId);
    if (existing && existing !== instanceId)
      throw new Error("This window is already bound to another application instance.");
    this.windows.set(windowId, instanceId);
    this.workers.set(windowId, `sync:${windowId}`);
  }

  worker(windowId: string): string {
    const worker = this.workers.get(windowId);
    if (!worker)
      throw new Error("This window is not bound to an application instance.");
    return worker;
  }

  require(windowId: string, instanceId: string): void {
    if (this.windows.get(windowId) !== instanceId)
      throw new Error("This window cannot use another application instance.");
  }

  close(windowId: string): void {
    this.windows.delete(windowId);
    this.workers.delete(windowId);
  }
}
