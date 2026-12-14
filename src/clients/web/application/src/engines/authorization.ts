export const policyVersion = 1;

export interface DecisionInput {
  authenticated?: boolean;
  pluginRequired?: boolean;
  pluginActive?: boolean;
  featureRequired?: boolean;
  featureEnabled?: boolean;
  minimumLevel?: number | null;
  planLevel?: number;
  permission?: string | null;
  permissions?: readonly string[];
  policyVersion?: number;
  supportedPolicyVersion?: number;
  signatureValid?: boolean;
  instanceMatches?: boolean;
  expired?: boolean;
  withinGrace?: boolean;
  afterExpiry?: string;
  operation?: string;
  membershipStatus?: string;
  userBindingMatches?: boolean;
  membershipMatches?: boolean;
  tenantMatches?: boolean;
  applicationMatches?: boolean;
  keyStatus?: string;
  explicitDenial?: boolean;
  commandOwnerMatches?: boolean;
  duplicateReplay?: boolean;
  permissionRevisionCurrent?: boolean;
}

export interface AuthorizationDecision {
  outcome: string;
  reasonCode: string;
  message: string;
}

export function decide(input: DecisionInput): AuthorizationDecision {
  if (!input.authenticated) return deny("Unauthenticated", "sign-in-required", "Sign in is required.");
  const membership = membershipDecision(input.membershipStatus ?? "Active");
  if (membership) return membership;
  if (input.userBindingMatches === false) return deny("UserBindingMismatch", "user-binding", "This authorization belongs to a different user.");
  if (input.membershipMatches === false) return deny("MembershipMismatch", "membership-binding", "This authorization belongs to a different membership.");
  if (input.tenantMatches === false) return deny("TenantMismatch", "tenant-binding", "This authorization belongs to a different tenant.");
  if (input.applicationMatches === false) return deny("ApplicationMismatch", "application-binding", "This authorization belongs to a different application.");
  if ((input.keyStatus ?? "active") === "unknown") return deny("UnknownSigningKey", "signing-key", "The signing key is not recognized.");
  if (input.keyStatus === "revoked") return deny("RevokedSigningKey", "signing-key", "The signing key has been revoked.");
  if ((input.policyVersion ?? policyVersion) !== (input.supportedPolicyVersion ?? policyVersion))
    return deny("PolicyIncompatible", "policy-version", "This application cannot read the entitlement policy.");
  if (input.signatureValid === false) return deny("InvalidEntitlement", "signature", "The entitlement snapshot is not valid.");
  if (input.instanceMatches === false) return deny("ApplicationInstanceMismatch", "instance-binding", "This entitlement belongs to a different application.");
  if (input.expired && !(input.withinGrace && input.afterExpiry === "read-only" && (input.operation ?? "read") === "read"))
    return deny("EntitlementExpired", "offline-expired", "The offline entitlement has expired. Connect to continue.");
  if (input.pluginRequired && !input.pluginActive) return deny("PluginNotActive", "plugin-inactive", "This capability is not active for the application.");
  if (input.featureRequired && input.featureEnabled === false) return deny("FeatureDisabled", "feature-disabled", "This feature is turned off.");
  if (input.featureRequired && input.minimumLevel != null && (input.planLevel ?? 0) < input.minimumLevel)
    return deny("UpgradeRequired", "subscription-level", "Available on a higher plan.");
  if (input.explicitDenial && input.permission) return deny("PermissionDenied", "permission-denied", "You do not have permission for this action.");
  if (input.permission && !(input.permissions ?? []).includes(input.permission))
    return deny("PermissionDenied", "permission", "You do not have permission for this action.");
  if (input.permissionRevisionCurrent === false) return deny("StaleAuthorization", "permission-revision", "The authorization revision is out of date.");
  if (input.commandOwnerMatches === false) return deny("CommandOwnerMismatch", "command-owner", "This queued action belongs to a different user.");
  if (input.duplicateReplay) return deny("DuplicateCommand", "duplicate-command", "This queued action was already submitted.");
  return { outcome: "Available", reasonCode: "allowed", message: "" };
}

function membershipDecision(status: string): AuthorizationDecision | null {
  if (status === "Active") return null;
  if (status === "Suspended") return deny("MembershipSuspended", "membership-suspended", "This membership is suspended.");
  if (status === "Revoked") return deny("MembershipRevoked", "membership-revoked", "This membership has been revoked.");
  if (status === "Expired") return deny("MembershipExpired", "membership-expired", "This membership has expired.");
  if (status === "Invited") return deny("MembershipInactive", "membership-invited", "This membership is not active.");
  if (status === "Unknown") return deny("MembershipDenied", "membership-unknown", "This user has no membership for the application.");
  return deny("MembershipInactive", "membership-inactive", "This membership is not active.");
}

export function effectivePermissions(roleGrants: readonly string[], userGrants: readonly string[], userDenials: readonly string[]): string[] {
  const effective = new Set([...roleGrants, ...userGrants]);
  for (const denial of userDenials) effective.delete(denial);
  return [...effective].sort();
}

export function offlineState(now: string, expiresAt: string, graceHours: number): "valid" | "grace" | "expired" {
  const current = Date.parse(now);
  const expires = Date.parse(expiresAt);
  if (current <= expires) return "valid";
  if (current <= expires + graceHours * 60 * 60 * 1000) return "grace";
  return "expired";
}

export function canonicalEntitlement(snapshot: {
  schemaVersion: number;
  policyVersion: number;
  tenantId: string;
  applicationCode: string;
  instanceId: string;
  subscriptionId: string;
  planId: string;
  planName: string;
  numericLevel: number;
  plugins: readonly string[];
  features: readonly { id: string; pluginId: string; enabled: boolean; minimumLevel: number | null }[];
  revision: number;
  issuedAt: string;
  validFrom: string;
  expiresAt: string;
  offlineWindowHours: number;
  offlineGraceHours: number;
  offlineAfterExpiry: string;
  keyId: string;
  issuer?: string;
  subject?: string;
  eaosUserId?: string;
  membershipId?: string;
  membershipRevision?: number;
  membershipStatus?: string;
  applicationProductId?: string;
  permissionRevision?: number;
  permissions?: readonly string[];
  denials?: readonly string[];
  roleIds?: readonly string[];
}): string {
  const plugins = [...snapshot.plugins].sort().map((item) => JSON.stringify(item)).join(",");
  const features = [...snapshot.features].sort((left, right) => left.id.localeCompare(right.id)).map((feature) =>
    `{"id":${JSON.stringify(feature.id)},"pluginId":${JSON.stringify(feature.pluginId)},"enabled":${feature.enabled ? "true" : "false"},"minimumLevel":${feature.minimumLevel ?? "null"}}`).join(",");
  if (snapshot.schemaVersion < 2) {
    return `{"schemaVersion":${snapshot.schemaVersion},"policyVersion":${snapshot.policyVersion},"tenantId":${JSON.stringify(snapshot.tenantId)},"applicationCode":${JSON.stringify(snapshot.applicationCode)},"instanceId":${JSON.stringify(snapshot.instanceId)},"subscriptionId":${JSON.stringify(snapshot.subscriptionId)},"planId":${JSON.stringify(snapshot.planId)},"planName":${JSON.stringify(snapshot.planName)},"numericLevel":${snapshot.numericLevel},"plugins":[${plugins}],"features":[${features}],"revision":${snapshot.revision},"issuedAt":${JSON.stringify(snapshot.issuedAt)},"validFrom":${JSON.stringify(snapshot.validFrom)},"expiresAt":${JSON.stringify(snapshot.expiresAt)},"offlineWindowHours":${snapshot.offlineWindowHours},"offlineGraceHours":${snapshot.offlineGraceHours},"offlineAfterExpiry":${JSON.stringify(snapshot.offlineAfterExpiry)},"keyId":${JSON.stringify(snapshot.keyId)}}`;
  }
  const permissions = [...(snapshot.permissions ?? [])].sort().map((item) => JSON.stringify(item)).join(",");
  const denials = [...(snapshot.denials ?? [])].sort().map((item) => JSON.stringify(item)).join(",");
  const roles = [...(snapshot.roleIds ?? [])].sort().map((item) => JSON.stringify(item)).join(",");
  const product = snapshot.applicationProductId || snapshot.applicationCode;
  return `{"schemaVersion":${snapshot.schemaVersion},"policyVersion":${snapshot.policyVersion},"issuer":${JSON.stringify(snapshot.issuer ?? "")},"subject":${JSON.stringify(snapshot.subject ?? "")},"eaosUserId":${JSON.stringify(snapshot.eaosUserId ?? "")},"membershipId":${JSON.stringify(snapshot.membershipId ?? "")},"membershipRevision":${snapshot.membershipRevision ?? 0},"membershipStatus":${JSON.stringify(snapshot.membershipStatus ?? "")},"tenantId":${JSON.stringify(snapshot.tenantId)},"applicationCode":${JSON.stringify(snapshot.applicationCode)},"applicationProductId":${JSON.stringify(product)},"instanceId":${JSON.stringify(snapshot.instanceId)},"subscriptionId":${JSON.stringify(snapshot.subscriptionId)},"planId":${JSON.stringify(snapshot.planId)},"planName":${JSON.stringify(snapshot.planName)},"numericLevel":${snapshot.numericLevel},"plugins":[${plugins}],"features":[${features}],"revision":${snapshot.revision},"permissionRevision":${snapshot.permissionRevision ?? 0},"permissions":[${permissions}],"denials":[${denials}],"roleIds":[${roles}],"issuedAt":${JSON.stringify(snapshot.issuedAt)},"validFrom":${JSON.stringify(snapshot.validFrom)},"expiresAt":${JSON.stringify(snapshot.expiresAt)},"offlineWindowHours":${snapshot.offlineWindowHours},"offlineGraceHours":${snapshot.offlineGraceHours},"offlineAfterExpiry":${JSON.stringify(snapshot.offlineAfterExpiry)},"keyId":${JSON.stringify(snapshot.keyId)}}`;
}

export function lockedOutcome(outcome: string | null | undefined): boolean {
  return outcome === "UpgradeRequired" || outcome === "FeatureDisabled" || outcome === "PermissionDenied";
}

export function customerUpgrade(planName: string): string {
  return `Available on the ${planName} plan.`;
}

const snapshotKey = "eaos.entitlement.snapshot";
const keyKey = "eaos.entitlement.public-key";
const activeUserKey = "eaos.session.active-user";

export interface VerificationKeyInfo {
  keyId: string;
  publicKey: string;
  status: string;
}

export function signingKeyStatus(keys: readonly VerificationKeyInfo[] | undefined, keyId: string): "active" | "retired" | "revoked" | "unknown" {
  const match = keys?.find((item) => item.keyId === keyId);
  if (!match) return "unknown";
  if (match.status === "active" || match.status === "retired" || match.status === "revoked") return match.status;
  return "unknown";
}

export async function verifySnapshot(snapshotJson: string, publicKeyBase64: string, keys?: readonly VerificationKeyInfo[]): Promise<boolean> {
  if (typeof crypto === "undefined" || !crypto.subtle) return false;
  const snapshot = JSON.parse(snapshotJson) as Parameters<typeof canonicalEntitlement>[0] & { signature?: string };
  if (!snapshot.signature) return false;
  const status = keys ? signingKeyStatus(keys, snapshot.keyId) : "active";
  if (status === "unknown" || status === "revoked") return false;
  const material = keys?.find((item) => item.keyId === snapshot.keyId)?.publicKey ?? publicKeyBase64;
  const payload = canonicalEntitlement(snapshot);
  const key = await crypto.subtle.importKey("spki", decodeBase64(material), { name: "ECDSA", namedCurve: "P-256" }, false, ["verify"]);
  return crypto.subtle.verify({ name: "ECDSA", hash: "SHA-256" }, key, decodeBase64(snapshot.signature), new TextEncoder().encode(payload));
}

export async function guardStoredEntitlement(instanceId: string, entitlement: string | null, operation: "read" | "write" | "admin", permission?: string | null): Promise<void> {
  const stored = readEntitlement();
  if (!stored) return;
  if (!(await verifySnapshot(stored.snapshot, stored.publicKey, stored.keys)))
    throw new Error("The entitlement snapshot is not valid.");
  const offline = typeof navigator !== "undefined" && navigator.onLine === false;
  const decision = offlineDecision(stored.snapshot, instanceId, entitlement, operation, new Date().toISOString(), offline ? { userId: readActiveUser() ?? undefined, permission: permission ?? undefined } : undefined);
  if (decision.outcome !== "Available") throw new Error(decision.message || "This action is not available.");
}

export interface OfflineBinding {
  userId?: string;
  membershipId?: string;
  tenantId?: string;
  applicationCode?: string;
  permission?: string;
  signatureValid?: boolean;
  keyStatus?: string;
}

export function offlineDecision(snapshotJson: string, instanceId: string, entitlement: string | null, operation: "read" | "write" | "admin", now: string, binding?: OfflineBinding): AuthorizationDecision {
  const snapshot = JSON.parse(snapshotJson) as {
    schemaVersion?: number;
    policyVersion: number;
    instanceId: string;
    tenantId?: string;
    applicationCode?: string;
    numericLevel: number;
    plugins: string[];
    features: { id: string; pluginId: string; enabled: boolean; minimumLevel: number | null }[];
    expiresAt: string;
    offlineGraceHours: number;
    offlineAfterExpiry: string;
    eaosUserId?: string;
    membershipId?: string;
    membershipStatus?: string;
    permissions?: string[];
    denials?: string[];
  };
  const state = offlineState(now, snapshot.expiresAt, snapshot.offlineGraceHours);
  const feature = entitlement ? snapshot.features.find((item) => item.id === entitlement) : undefined;
  const userBound = Boolean(binding?.userId);
  return decide({
    authenticated: true,
    membershipStatus: snapshot.membershipStatus || "Active",
    userBindingMatches: userBound ? snapshot.eaosUserId === binding?.userId : true,
    membershipMatches: binding?.membershipId ? snapshot.membershipId === binding.membershipId : true,
    tenantMatches: binding?.tenantId ? snapshot.tenantId === binding.tenantId : true,
    applicationMatches: binding?.applicationCode ? snapshot.applicationCode === binding.applicationCode : true,
    pluginRequired: Boolean(feature),
    pluginActive: feature ? snapshot.plugins.includes(feature.pluginId) : true,
    featureRequired: Boolean(feature),
    featureEnabled: feature ? feature.enabled : true,
    minimumLevel: feature?.minimumLevel ?? null,
    planLevel: snapshot.numericLevel,
    permission: binding?.permission,
    permissions: snapshot.permissions,
    explicitDenial: Boolean(binding?.permission && snapshot.denials?.includes(binding.permission)),
    policyVersion: snapshot.policyVersion,
    signatureValid: binding?.signatureValid ?? true,
    keyStatus: binding?.keyStatus,
    instanceMatches: snapshot.instanceId === instanceId,
    expired: state !== "valid",
    withinGrace: state === "grace",
    afterExpiry: snapshot.offlineAfterExpiry,
    operation
  });
}

export function storeEntitlement(snapshot: string, publicKey: string, userId?: string, keys?: readonly VerificationKeyInfo[]): void {
  if (typeof localStorage === "undefined") return;
  const encodedKeys = JSON.stringify(keys ?? []);
  if (!userId) {
    localStorage.setItem(snapshotKey, snapshot);
    localStorage.setItem(keyKey, publicKey);
    localStorage.setItem(`${keyKey}.ring`, encodedKeys);
    return;
  }
  localStorage.setItem(scoped(userId, "snapshot"), snapshot);
  localStorage.setItem(scoped(userId, "public-key"), publicKey);
  localStorage.setItem(scoped(userId, "keys"), encodedKeys);
  localStorage.setItem(activeUserKey, userId);
}

export function readEntitlement(): { snapshot: string; publicKey: string; keys?: VerificationKeyInfo[] } | null {
  if (typeof localStorage === "undefined") return null;
  const userId = localStorage.getItem(activeUserKey);
  const snapshot = userId ? localStorage.getItem(scoped(userId, "snapshot")) : localStorage.getItem(snapshotKey);
  const publicKey = userId ? localStorage.getItem(scoped(userId, "public-key")) : localStorage.getItem(keyKey);
  const ring = userId ? localStorage.getItem(scoped(userId, "keys")) : localStorage.getItem(`${keyKey}.ring`);
  if (!snapshot || !publicKey) return null;
  return { snapshot, publicKey, keys: ring ? JSON.parse(ring) as VerificationKeyInfo[] : undefined };
}

export function readActiveUser(): string | null {
  if (typeof localStorage === "undefined") return null;
  return localStorage.getItem(activeUserKey);
}

export interface SessionIdentity {
  readonly userName: string | null;
  readonly planName: string | null;
}

/** Authenticated display name and subscription name from the stored entitlement snapshot. */
export function readSessionIdentity(): SessionIdentity {
  const active = readActiveUser();
  const stored = readEntitlement();
  if (!stored) return { userName: active, planName: null };
  try {
    const parsed = JSON.parse(stored.snapshot) as { subject?: unknown; planName?: unknown; eaosUserId?: unknown };
    return {
      userName: identityText(parsed.subject) ?? identityText(parsed.eaosUserId) ?? active,
      planName: identityText(parsed.planName)
    };
  } catch {
    return { userName: active, planName: null };
  }
}

function identityText(value: unknown): string | null {
  return typeof value === "string" && value.trim() ? value.trim() : null;
}

export function signOutLocal(): void {
  if (typeof localStorage === "undefined") return;
  localStorage.removeItem(activeUserKey);
}

function scoped(userId: string, name: string): string {
  return `eaos.user.${encodeURIComponent(userId)}.${name}`;
}

function deny(outcome: string, reasonCode: string, message: string): AuthorizationDecision {
  return { outcome, reasonCode, message };
}

function decodeBase64(value: string): Uint8Array<ArrayBuffer> {
  const binary = atob(value);
  const bytes = new Uint8Array(binary.length);
  for (let index = 0; index < binary.length; index += 1) bytes[index] = binary.charCodeAt(index);
  return bytes;
}
