import { describe, expect, it } from "vitest";
import { authenticationFromFailure, grantVerifiedAccess, reconcileAuthentication } from "./authenticationReconciliation";
import { InstanceDatabaseSet, type InstanceBinding } from "./instanceDatabase";

const north: InstanceBinding = { tenantId: "tenant-north", applicationCode: "commerce", instanceId: "commerce-north" };
const south: InstanceBinding = { tenantId: "tenant-south", applicationCode: "commerce", instanceId: "commerce-south" };
const command = { commandId: "cmd-1", userId: "user-1", payload: "sale" };

function opened(): InstanceDatabaseSet {
  const databases = new InstanceDatabaseSet();
  databases.open(north);
  databases.open(south);
  return databases;
}

describe("authentication reconciliation", () => {
  it("rejects access after a server revocation and blocks that instance only", () => {
    const databases = opened();
    grantVerifiedAccess(databases, north);
    grantVerifiedAccess(databases, south);
    expect(authenticationFromFailure("invalid-session")).toBe("rejected");
    reconcileAuthentication(databases, north.instanceId, "invalid-session");
    expect(() => databases.enqueue(north.instanceId, command)).toThrow(/blocked/);
    databases.enqueue(south.instanceId, command);
    expect(databases.pending(south.instanceId)).toHaveLength(1);
  });

  it("blocks protected work while a session is restricted or expired", () => {
    const databases = opened();
    grantVerifiedAccess(databases, north);
    reconcileAuthentication(databases, north.instanceId, "password-change-required");
    expect(() => databases.enqueue(north.instanceId, command)).toThrow(/blocked/);
    reconcileAuthentication(databases, north.instanceId, "session-expired");
    expect(() => databases.enqueue(north.instanceId, command)).toThrow(/blocked/);
    expect(authenticationFromFailure("account-inactive")).toBe("rejected");
  });

  it("does not upgrade anonymous or restricted state when the network fails", () => {
    const databases = opened();
    expect(reconcileAuthentication(databases, north.instanceId, "network")).toBe(false);
    expect(() => databases.enqueue(north.instanceId, command)).toThrow(/blocked/);
    databases.setAuthentication(north.instanceId, "restricted");
    expect(reconcileAuthentication(databases, north.instanceId, "network")).toBe(false);
    expect(() => databases.enqueue(north.instanceId, command)).toThrow(/blocked/);
    expect(databases.pending(south.instanceId)).toHaveLength(0);
  });

  it("restores only the instance the server verified", () => {
    const databases = opened();
    reconcileAuthentication(databases, north.instanceId, "invalid-session");
    reconcileAuthentication(databases, south.instanceId, "invalid-session");
    grantVerifiedAccess(databases, north);
    databases.enqueue(north.instanceId, command);
    expect(() => databases.enqueue(south.instanceId, command)).toThrow(/blocked/);
  });
});
