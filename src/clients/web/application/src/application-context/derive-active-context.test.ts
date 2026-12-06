import { describe, expect, it } from "vitest";
import type { DevelopmentCatalogue } from "./contracts";
import { deriveActiveContext } from "./derive-active-context";
import { matchRoute } from "../router/routes";

const catalogue: DevelopmentCatalogue = {
  resolution: "development-only",
  authoritativeSource: "server-configuration",
  productionAuthentication: "not-implemented",
  tenant: { id: "dev-tenant", displayName: "Development Tenant" },
  applications: [
    {
      code: "commerce",
      name: "DruChi Commerce",
      businessFunctionalityImplemented: false,
      instances: [
        instance("dev-commerce-north", "dev-firm-north", "North Trading"),
        instance("dev-commerce-south", "dev-firm-south", "South Trading")
      ]
    },
    {
      code: "academy",
      name: "DruChi Academy",
      businessFunctionalityImplemented: false,
      instances: [instance("dev-academy-campus", "dev-firm-campus", "Campus Academy")]
    }
  ]
};

describe("active application context", () => {
  it("keeps firm and instance empty until an instance is selected", () => {
    const active = deriveActiveContext(catalogue, matchRoute("/applications/commerce"));
    expect(active.application?.code).toBe("commerce");
    expect(active.firm).toBeNull();
    expect(active.instance).toBeNull();
    expect(active.instanceProblem).toBe("not-selected");
  });

  it("changes the active firm when the commerce instance changes", () => {
    const north = deriveActiveContext(catalogue, matchRoute("/applications/commerce/instances/dev-commerce-north"));
    const south = deriveActiveContext(catalogue, matchRoute("/applications/commerce/instances/dev-commerce-south"));
    expect(north.firm?.name).toBe("North Trading");
    expect(south.firm?.name).toBe("South Trading");
    expect(south.instance?.instanceId).not.toBe(north.instance?.instanceId);
  });

  it("does not activate an instance from a different application", () => {
    const active = deriveActiveContext(catalogue, matchRoute("/applications/commerce/instances/dev-academy-campus"));
    expect(active.application?.code).toBe("commerce");
    expect(active.firm).toBeNull();
    expect(active.instance).toBeNull();
    expect(active.instanceProblem).toBe("different-application");
  });
});

function instance(instanceId: string, firmId: string, firmName: string) {
  return {
    instanceId,
    firmId,
    firmName,
    label: `${firmName} instance`,
    source: "development-fixture" as const,
    databaseIsolation: "isolated-instance-database-not-provisioned" as const
  };
}
