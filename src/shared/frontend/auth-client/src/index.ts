// Authentication clients are intentionally separated by security audience.
// This package contains shared client-side contract types only.
export type IdentityAudience = "SaaSManagement" | "Tenant";
export interface IdentitySessionDescriptor {
  audience: IdentityAudience;
  expiresAt: string;
}
