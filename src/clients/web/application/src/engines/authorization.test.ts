import { describe, expect, it } from "vitest";
import vectorsFile from "../../../../../../src/shared/authorization/authorization-vectors.json";
import { identityHeaders, loadVerificationKey } from "./api";
import { canonicalEntitlement, customerUpgrade, decide, effectivePermissions, offlineDecision, offlineState, readSessionIdentity, storeEntitlement, verifySnapshot } from "./authorization";
import { memoryStore, OfflineUserSession } from "./offlineSession";
import { authorizationUrl, createPkcePair } from "./oidcPkce";
import { createAndroidSessionStore, createTauriSessionStore, createWebSessionStore, offlineWriteAllowed } from "./platformStorage";

const vectors = vectorsFile as {
  decisions: { name: string; input: Parameters<typeof decide>[0]; outcome: string }[];
  permissions: { name: string; roles: string[]; grants: string[]; denials: string[]; expected: string[] }[];
  offline: { name: string; now: string; expiresAt: string; graceHours: number; state: "valid" | "grace" | "expired" }[];
  canonical: {
    schemaVersion: number; policyVersion: number; tenantId: string; applicationCode: string; instanceId: string; subscriptionId: string;
    planId: string; planName: string; numericLevel: number; plugins: string[]; features: { id: string; pluginId: string; enabled: boolean; minimumLevel: number | null }[];
    revision: number; issuedAt: string; validFrom: string; expiresAt: string; offlineWindowHours: number; offlineGraceHours: number;
    offlineAfterExpiry: string; keyId: string; payload: string;
  };
};

describe("authorization conformance", () => {
  it("matches the shared decision, permission, offline, and canonical vectors", () => {
    for (const item of vectors.decisions) expect(decide(item.input).outcome, item.name).toBe(item.outcome);
    for (const item of vectors.permissions) expect(effectivePermissions(item.roles, item.grants, item.denials), item.name).toEqual(item.expected);
    for (const item of vectors.offline) expect(offlineState(item.now, item.expiresAt, item.graceHours), item.name).toBe(item.state);
    expect(canonicalEntitlement(vectors.canonical)).toBe(vectors.canonical.payload);
    const userCanonical = (vectorsFile as { canonicalUser: Parameters<typeof canonicalEntitlement>[0] & { payload: string } }).canonicalUser;
    expect(canonicalEntitlement(userCanonical)).toBe(userCanonical.payload);
    expect(customerUpgrade("Commerce Plus")).toBe("Available on the Commerce Plus plan.");
    expect(customerUpgrade("Commerce Plus")).not.toMatch(/\d/);
  });

  it("evaluates an offline snapshot without trusting a changed plan and keeps the snapshot readable after expiry", () => {
    const snapshot = {
      ...vectors.canonical,
      plugins: ["sales"],
      features: [
        { id: "sales.bulk-discount", pluginId: "sales", enabled: true, minimumLevel: 2 },
        { id: "sales.item-discount", pluginId: "sales", enabled: true, minimumLevel: null }
      ],
      expiresAt: "2026-12-11T00:00:00Z",
      offlineGraceHours: 24,
      offlineAfterExpiry: "read-only"
    };
    const encoded = JSON.stringify(snapshot);
    expect(offlineDecision(encoded, snapshot.instanceId, "sales.item-discount", "read", "2026-12-08T00:00:00Z").outcome).toBe("Available");
    expect(offlineDecision(encoded, snapshot.instanceId, "sales.bulk-discount", "read", "2026-12-08T00:00:00Z").outcome).toBe("UpgradeRequired");
    expect(offlineDecision(encoded, "other-instance", "sales.item-discount", "read", "2026-12-08T00:00:00Z").outcome).toBe("ApplicationInstanceMismatch");
    expect(offlineDecision(encoded, snapshot.instanceId, "sales.item-discount", "read", "2026-12-11T12:00:00Z").outcome).toBe("Available");
    expect(offlineDecision(encoded, snapshot.instanceId, "sales.item-discount", "write", "2026-12-11T12:00:00Z").outcome).toBe("EntitlementExpired");
    expect(offlineDecision(encoded, snapshot.instanceId, "sales.item-discount", "read", "2026-12-12T12:00:00Z").outcome).toBe("EntitlementExpired");
    expect(encoded).toContain("sales.item-discount");
  });

  it("binds offline authorization to one user and keeps rejected data", async () => {
    const userCanonical = (vectorsFile as { canonicalUser: Parameters<typeof canonicalEntitlement>[0] & { payload: string; eaosUserId: string; membershipId: string; permissions: string[]; denials: string[] } }).canonicalUser;
    const snapshot = JSON.stringify(userCanonical);
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "read", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId, permission: "product.read" }).outcome).toBe("Available");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "read", "2026-12-08T00:00:00Z", { userId: "user-b", permission: "product.read" }).outcome).toBe("UserBindingMismatch");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "write", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId, membershipId: "other-membership", permission: "product.read" }).outcome).toBe("MembershipMismatch");
    expect(offlineDecision(snapshot, "other-instance", null, "read", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId }).outcome).toBe("ApplicationInstanceMismatch");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "read", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId, tenantId: "tenant-b" }).outcome).toBe("TenantMismatch");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "read", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId, applicationCode: "academy" }).outcome).toBe("ApplicationMismatch");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "write", "2026-12-08T00:00:00Z", { userId: userCanonical.eaosUserId, permission: "product.archive" }).outcome).toBe("PermissionDenied");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "write", "2026-12-11T12:00:00Z", { userId: userCanonical.eaosUserId, permission: "product.read" }).outcome).toBe("EntitlementExpired");
    expect(offlineDecision(snapshot, userCanonical.instanceId, null, "admin", "2026-12-11T12:00:00Z", { userId: userCanonical.eaosUserId, permission: "product.read" }).outcome).toBe("EntitlementExpired");
    const pair = await crypto.subtle.generateKey({ name: "ECDSA", namedCurve: "P-256" }, true, ["sign", "verify"]);
    const payload = canonicalEntitlement(userCanonical);
    const signature = await crypto.subtle.sign({ name: "ECDSA", hash: "SHA-256" }, pair.privateKey, new TextEncoder().encode(payload));
    const publicKey = await crypto.subtle.exportKey("spki", pair.publicKey);
    const signed = JSON.stringify({ ...userCanonical, signature: btoa(String.fromCharCode(...new Uint8Array(signature))) });
    const exported = btoa(String.fromCharCode(...new Uint8Array(publicKey)));
    expect(await verifySnapshot(signed, exported)).toBe(true);
    const modified = signed.replace("product.read", "product.create");
    expect(await verifySnapshot(modified, exported)).toBe(false);
    const session = new OfflineUserSession(memoryStore());
    session.signIn("user-a");
    session.enqueue({ operationId: "op-1", tenantId: "tenant-a", applicationCode: "commerce", instanceId: "commerce-1", eaosUserId: "user-a", membershipId: "membership-a", permissionRevision: 7, createdAt: "2026-12-08T00:00:00Z", permission: "product.update", operation: "write", payload: "{\"sku\":\"KEEP\"}" });
    session.saveRecord({ id: "row-1", tenantId: "tenant-a", applicationCode: "commerce", instanceId: "commerce-1", eaosUserId: "user-a", membershipId: "membership-a", permissionRevision: 7, createdAt: "2026-12-08T00:00:00Z", payload: "{\"sku\":\"KEEP\"}" });
    session.signOut();
    session.signIn("user-b");
    expect(() => session.queueFor("user-a")).toThrow(/different user/);
    expect(session.queueFor("user-b")).toEqual([]);
    session.signOut();
    session.signIn("user-a");
    expect(session.recordsFor("user-a")[0]?.payload).toContain("KEEP");
    expect(offlineWriteAllowed("unprotected", "valid")).toBe(false);
    expect(offlineWriteAllowed("platform-protected", "valid")).toBe(true);
    expect(offlineWriteAllowed("platform-protected", "grace")).toBe(false);
    expect(createWebSessionStore(localStorage).assurance).toBe("unprotected");
    expect(createTauriSessionStore().assurance).toBe("unavailable");
    expect(createAndroidSessionStore().assurance).toBe("unavailable");
    const pkce = await createPkcePair();
    const url = authorizationUrl({ authority: "https://idp.example", clientId: "eaos-web", redirectUri: "http://127.0.0.1/callback" }, pkce.challenge, "state-1", "nonce-1");
    expect(url).toContain("code_challenge_method=S256");
    expect(url).not.toContain("client_secret");
  });

  it("sends an explicit development subject and does not send one from a production build", async () => {
    expect(identityHeaders({ mode: "production", developmentSubject: "dev-operator" })).toEqual({});
    expect(identityHeaders({ mode: "development", developmentSubject: "" })).toEqual({});
    expect(identityHeaders({ mode: "development", developmentSubject: "reader,admin" })).toEqual({});
    expect(identityHeaders({ mode: "development", developmentSubject: "reader" })).toEqual({ "X-EAOS-Development-User": "reader" });
    expect(identityHeaders({ mode: "development", authorization: "token-1", developmentSubject: "reader" })).toEqual({ Authorization: "Bearer token-1" });
    const seen: Record<string, string>[] = [];
    const fetchImpl = async (_input: RequestInfo | URL, init?: RequestInit) => {
      seen.push({ ...(init?.headers as Record<string, string>) });
      return new Response(JSON.stringify({ keyId: "k", publicKey: "p" }), { status: 200 });
    };
    await loadVerificationKey("http://localhost:5000", fetchImpl as typeof fetch);
    expect(seen[0]["X-EAOS-Development-User"]).toBe(import.meta.env.VITE_EAOS_DEVELOPMENT_USER ?? "dev-operator");
    expect(seen[0]["X-EAOS-Roles"]).toBeUndefined();
    expect(seen[0]["X-EAOS-Permissions"]).toBeUndefined();
  });

  it("reads the subscription display name from the snapshot instead of the numeric level", () => {
    storeEntitlement(JSON.stringify({ subject: "Ada Operator", planName: "Starter", numericLevel: 4 }), "public-key", "ada");
    expect(readSessionIdentity()).toEqual({ userName: "Ada Operator", planName: "Starter" });
    localStorage.clear();
  });
});
