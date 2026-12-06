import { describe, expect, it } from "vitest";
import { parseDevelopmentCatalogue } from "./parse-development-context";

const catalogue = {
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
        {
          instanceId: "dev-commerce-north",
          firmId: "dev-firm-north",
          firmName: "North Trading",
          label: "North Trading instance",
          source: "development-fixture",
          databaseIsolation: "isolated-instance-database-not-provisioned"
        }
      ]
    }
  ]
};

describe("development context parsing", () => {
  it("accepts the server catalogue", () => {
    expect(parseDevelopmentCatalogue(catalogue).tenant.id).toBe("dev-tenant");
  });

  it("rejects a connection string field or value", () => {
    expect(() => parseDevelopmentCatalogue({ ...catalogue, connectionString: "Server=secret" })).toThrow(/forbidden field/i);
    expect(() => parseDevelopmentCatalogue({
      ...catalogue,
      tenant: { id: "dev-tenant", displayName: "Server=secret" }
    })).toThrow(/connection material/i);
  });

  it("rejects a context that claims business functionality is implemented", () => {
    const claimed = structuredClone(catalogue);
    claimed.applications[0].businessFunctionalityImplemented = true;
    expect(() => parseDevelopmentCatalogue(claimed)).toThrow(/business functionality/i);
  });
});
