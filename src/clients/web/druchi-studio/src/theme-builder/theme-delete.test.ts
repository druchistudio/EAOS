import { describe, expect, it } from "vitest";
import { deletionDecision, themeAfterDeletion } from "./theme-delete";

const fallback = { themeId: "eaos-admin-default", themeName: "EAOS Admin Default", ownerType: "eaos" as const };
const draft = { themeId: "eaos-admin-new-2", themeName: "New admin theme", ownerType: "eaos" as const };
const tenant = { themeId: "eaos-admin-tenant-owned", themeName: "Tenant theme", ownerType: "tenant" as const };

describe("session theme deletion", () => {
  it("blocks the last theme, a tenant owner, the fallback, and the runtime theme", () => {
    expect(deletionDecision(fallback, [fallback], fallback.themeId, null).reason).toContain("last theme");
    expect(deletionDecision(fallback, [fallback, draft], fallback.themeId, null).reason).toContain("session fallback");
    expect(deletionDecision(tenant, [fallback, tenant], fallback.themeId, null).reason).toContain("Tenant-owned");
    expect(deletionDecision(draft, [fallback, draft], draft.themeId, null).reason).toContain("active Admin runtime theme");
    expect(deletionDecision(draft, [fallback, draft], fallback.themeId, "import").reason).toContain("import");
    expect(deletionDecision(draft, [fallback, draft], fallback.themeId, "delete").reason).toContain("already in progress");
    expect(deletionDecision(draft, [fallback, draft], fallback.themeId, null).allowed).toBe(true);
  });

  it("selects the fallback after deletion and otherwise the first remaining theme", () => {
    expect(themeAfterDeletion([draft, fallback])?.themeId).toBe(fallback.themeId);
    expect(themeAfterDeletion([tenant])?.themeId).toBe(tenant.themeId);
    expect(themeAfterDeletion([])).toBeNull();
  });
});
