export interface QueuedOfflineCommand {
  operationId: string;
  tenantId: string;
  applicationCode: string;
  instanceId: string;
  eaosUserId: string;
  membershipId: string;
  permissionRevision: number;
  createdAt: string;
  permission: string;
  operation: "read" | "write" | "admin";
  payload: string;
}

export interface LocalRecord {
  id: string;
  tenantId: string;
  applicationCode: string;
  instanceId: string;
  eaosUserId: string;
  membershipId: string;
  permissionRevision: number;
  createdAt: string;
  payload: string;
}

export interface SessionStore {
  get(key: string): string | null;
  set(key: string, value: string): void;
  remove(key: string): void;
}

export class OfflineUserSession {
  private activeUserId: string | null = null;

  constructor(private readonly store: SessionStore) {}

  signIn(userId: string): void {
    this.activeUserId = userId;
    this.store.set(activeKey, userId);
  }

  signOut(): void {
    this.activeUserId = null;
    this.store.remove(activeKey);
  }

  activeUser(): string | null {
    return this.activeUserId;
  }

  enqueue(command: QueuedOfflineCommand): void {
    this.requireOwner(command.eaosUserId);
    const current = this.readList<QueuedOfflineCommand>(queueKey(command.eaosUserId));
    current.push(command);
    this.store.set(queueKey(command.eaosUserId), JSON.stringify(current));
  }

  queueFor(userId: string): QueuedOfflineCommand[] {
    this.requireOwner(userId);
    return this.readList<QueuedOfflineCommand>(queueKey(userId));
  }

  saveRecord(record: LocalRecord): void {
    this.requireOwner(record.eaosUserId);
    const current = this.readList<LocalRecord>(recordKey(record.eaosUserId));
    current.push(record);
    this.store.set(recordKey(record.eaosUserId), JSON.stringify(current));
  }

  recordsFor(userId: string): LocalRecord[] {
    this.requireOwner(userId);
    return this.readList<LocalRecord>(recordKey(userId));
  }

  private requireOwner(userId: string): void {
    if (this.activeUserId !== userId) throw new Error("This local data belongs to a different user.");
  }

  private readList<T>(key: string): T[] {
    const value = this.store.get(key);
    if (!value) return [];
    return JSON.parse(value) as T[];
  }
}

const activeKey = "eaos.offline.active-user";
const queueKey = (userId: string) => `eaos.offline.queue.${userId}`;
const recordKey = (userId: string) => `eaos.offline.records.${userId}`;

export function memoryStore(): SessionStore {
  const values = new Map<string, string>();
  return {
    get: (key) => values.get(key) ?? null,
    set: (key, value) => { values.set(key, value); },
    remove: (key) => { values.delete(key); }
  };
}
