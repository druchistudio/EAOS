import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { resolveListPresentation } from "../../../application/src/engines/listPresentation.ts";
import { ManagementListView } from "./ManagementListView";
import { databaseRecords, managementLists, omitSecrets, recordsFor } from "./managementLists";

const sections = Object.values(managementLists);

describe("SMP management lists", () => {
  it("uses the shared list metadata and keeps secrets and delete off the operational lists", () => {
    for (const entity of sections) {
      expect(resolveListPresentation(entity).issues).toEqual([]);
      expect(entity.list.allowDelete).toBe(false);
      expect(entity.list.allowClone).toBe(false);
      expect(entity.fields.some((field) => /connection|password|secret|credential|signing/i.test(field.id))).toBe(false);
    }
    expect(managementLists.plans.list.columns).not.toContain("internalLevel");
    expect(managementLists.plans.list.availableColumns).toContain("internalLevel");
    expect(managementLists.entitlements.list.columns).toContain("minimumLevel");
    expect(managementLists.migrations.list.allowView).toBe(false);
    expect(managementLists.migrations.actions).toEqual([]);
    expect(managementLists.provisioning.actions.map((action) => action.id)).toEqual(["retry"]);
    expect(managementLists.tenants.actions.map((action) => action.id)).toEqual(["suspend", "activate"]);
    expect(managementLists.payments.list.allowDelete).toBe(false);
    expect(managementLists.databases.list.rowActions).toEqual(["view"]);
  });

  it("drops connection material before a database row is rendered", () => {
    const [row] = databaseRecords([{
      databaseName: "tenant_shop",
      tenantName: "North",
      applicationCode: "commerce",
      instanceId: "inst-1",
      provisioningMode: "AutomaticDatabase",
      databaseAvailability: "Available",
      provisioningState: "Completed",
      error: "",
      connectionString: "Server=sql;Password=secret",
      configurationReference: "TenantDatabases",
      namePrefix: "eaos",
      connectionProfileId: "profile-1"
    }]);
    expect(row?.values.databaseName).toBe("tenant_shop");
    expect(JSON.stringify(row?.values)).not.toMatch(/Password|connectionString|profile-1|TenantDatabases/);
    expect(JSON.stringify(omitSecrets({ connectionString: "Password=secret", databaseName: "tenant_shop" }))).not.toMatch(/Password/);
  });

  it("renders every management list through the shared engine on a table and on cards", () => {
    const samples: Record<string, Record<string, unknown>[]> = {
      applications: [{ code: "commerce", name: "DruChi Commerce", version: "1.0.0", status: "active", summary: "Shop" }],
      plugins: [{ id: "sample-plugin-alpha", name: "Sample Plugin Alpha", version: "1.0.0", publisher: "DruChi", category: "catalogue", status: "registered", price: null, dependencies: [] }],
      payments: [{ paymentId: "pay-1", tenantName: "North", applicationCode: "commerce", invoiceNumber: "INV-1", amount: 10, currencyCode: "USD", state: "UnderVerification", submittedAtUtc: "2026-12-08T00:00:00Z", statusLabel: "Verification in Progress" }],
      plans: [{ id: "commerce-growth", applicationCode: "commerce", displayName: "Growth", priceAmount: 20, currencyCode: "USD", sample-plugin-zetaPeriod: "month", status: "active", revision: 2, internalLevel: 3, description: "Growth plan" }],
      entitlements: [{ id: "commerce-growth", applicationCode: "commerce", displayName: "Growth", revision: 2, features: [{ id: "feature-1", name: "Variants", pluginId: "sample-plugin-alpha", enabled: true, internalMinimumLevel: 2, customerUpgrade: "Growth" }] }],
      tenants: [{ id: "tenant-1", name: "North Trading", status: "active", applicationCount: 1, instanceCount: 1, registeredAtUtc: "2026-12-01" }],
      instances: [{ id: "inst-1", tenantName: "North Trading", applicationCode: "commerce", hostname: "north.example", planName: "Growth", provisioningState: "Completed", status: "ready" }],
      databases: [{ databaseName: "tenant_shop", tenantName: "North Trading", applicationCode: "commerce", instanceId: "inst-1", provisioningMode: "AutomaticDatabase", databaseAvailability: "Available", provisioningState: "Completed" }],
      provisioning: [{ id: "inst-2", tenantName: "North Trading", applicationCode: "commerce", databaseName: "tenant_shop", provisioningState: "Completed", updatedAtUtc: "2026-12-08T01:00:00Z", provisioningError: "" }],
      migrations: [{ pluginId: "sample-plugin-alpha", migrationId: "20261208", instanceId: "inst-1", status: "Succeeded", startedAtUtc: "2026-12-08T01:00:00Z", finishedAtUtc: "2026-12-08T01:01:00Z", error: "" }]
    };
    for (const [id, source] of Object.entries(samples)) {
      const entity = managementLists[id as keyof typeof managementLists];
      const table = render(<ManagementListView entity={entity} records={recordsFor(id as keyof typeof managementLists, source)} status="ready" presentation="table" />);
      expect(document.querySelector(`[data-entity='${entity.id}'][data-list-implementation='eaos-list-view-engine'][data-presentation='table']`)).toBeTruthy();
      expect(screen.getByRole("table", { name: entity.name })).toBeTruthy();
      if (id === "plans") expect(screen.queryByRole("columnheader", { name: "Internal level" })).toBeNull();
      table.unmount();
      const cards = render(<ManagementListView entity={entity} records={recordsFor(id as keyof typeof managementLists, source)} status="ready" presentation="cards" />);
      expect(document.querySelector(`[data-entity='${entity.id}'][data-presentation='cards']`)).toBeTruthy();
      expect(document.querySelector("[data-list-implementation='eaos-list-cards']")).toBeTruthy();
      cards.unmount();
    }
  });

  it("confirms tenant suspension and offers provisioning retry only when the record is eligible", async () => {
    const user = userEvent.setup();
    const onAction = vi.fn();
    const { unmount } = render(
      <ManagementListView
        entity={managementLists.tenants}
        records={recordsFor("tenants", [{ id: "tenant-1", name: "North Trading", status: "active", applicationCount: 1, instanceCount: 1, registeredAtUtc: "2026-12-01" }])}
        status="ready"
        presentation="cards"
        onAction={onAction}
      />
    );
    await user.click(screen.getByRole("button", { name: "Actions" }));
    expect(screen.getByRole("menuitem", { name: "View" })).toBeTruthy();
    expect(screen.queryByRole("menuitem", { name: "Delete" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Activate" })).toBeNull();
    await user.click(screen.getByRole("menuitem", { name: "Suspend" }));
    expect(onAction).not.toHaveBeenCalled();
    expect(screen.getByRole("dialog", { name: "Suspend" }).textContent).toContain("North Trading");
    await user.click(screen.getByRole("button", { name: "Suspend" }));
    expect(onAction).toHaveBeenCalledWith("suspend", expect.objectContaining({ id: "tenant-1" }));
    unmount();

    render(
      <ManagementListView
        entity={managementLists.provisioning}
        records={recordsFor("provisioning", [
          { id: "failed-1", tenantName: "North", applicationCode: "commerce", provisioningState: "Failed", provisioningError: "The application database operation failed." },
          { id: "done-1", tenantName: "South", applicationCode: "commerce", provisioningState: "Completed" },
          { id: "recovery-1", tenantName: "East", applicationCode: "commerce", provisioningState: "RecoveryRequired" }
        ])}
        status="ready"
        presentation="cards"
        onAction={onAction}
      />
    );
    const actionsFor = (id: string) => {
      const record = document.querySelector(`[data-record-id='${id}']`);
      const button = record?.querySelector("button[aria-label='Actions']");
      if (!(button instanceof HTMLButtonElement)) throw new Error(`No actions for ${id}`);
      return button;
    };
    await user.click(actionsFor("failed-1"));
    expect(screen.getByRole("menuitem", { name: "Retry" })).toBeTruthy();
    expect(screen.queryByRole("menuitem", { name: "Delete" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Edit" })).toBeNull();
    await user.click(actionsFor("failed-1"));
    await user.click(actionsFor("done-1"));
    expect(screen.queryByRole("menuitem", { name: "Retry" })).toBeNull();
    await user.click(actionsFor("done-1"));
    await user.click(actionsFor("recovery-1"));
    expect(screen.queryByRole("menuitem", { name: "Retry" })).toBeNull();
  });

  it("keeps migration history free of edit and delete", () => {
    render(
      <ManagementListView
        entity={managementLists.migrations}
        records={recordsFor("migrations", [{ pluginId: "sample-plugin-alpha", migrationId: "20261208", instanceId: "inst-1", status: "Succeeded" }])}
        status="ready"
        presentation="cards"
      />
    );
    expect(screen.queryByRole("button", { name: "Actions" })).toBeNull();
    expect(screen.getByText("sample-plugin-alpha")).toBeTruthy();
  });
});
