import { describe, expect, it } from "vitest";
import { DesktopWindows, InstanceDatabaseSet } from "./instanceDatabase";

describe("per-instance local databases", () => {
  it("keeps pending work attached to the instance that queued it", () => {
    const databases = new InstanceDatabaseSet();
    const north = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-north001" };
    const south = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-south001" };
    databases.open(north);
    databases.open(south);
    databases.setAuthentication(north.instanceId, "access");
    databases.enqueue(north.instanceId, { commandId: "cmd-1", userId: "user-1", payload: "north" });
    databases.setCursor(north.instanceId, "cursor-north");
    databases.switchTo(south);
    databases.setAuthentication(south.instanceId, "access");
    databases.enqueue(south.instanceId, { commandId: "cmd-2", userId: "user-1", payload: "south" });
    databases.setCursor(south.instanceId, "cursor-south");

    expect(databases.pending(north.instanceId).map(command => command.payload)).toEqual(["north"]);
    expect(databases.cursor(north.instanceId)).toBe("cursor-north");
    expect(databases.pending(south.instanceId).map(command => command.payload)).toEqual(["south"]);
    expect(databases.cursor(south.instanceId)).toBe("cursor-south");
    expect(() => databases.open({ ...north, tenantId: "tenant-2" })).toThrow(/different application instance/);
  });

  it("does not let one desktop window change another window", () => {
    const databases = new InstanceDatabaseSet();
    const north = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-north001" };
    const south = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-south001" };
    databases.open(north);
    databases.open(south);
    databases.setAuthentication(north.instanceId, "access");
    databases.enqueue(north.instanceId, { commandId: "cmd-1", userId: "user-1", payload: "north" });
    const windows = new DesktopWindows();
    windows.open("window-a", north.instanceId);
    windows.open("window-b", south.instanceId);
    windows.require("window-a", north.instanceId);
    expect(windows.worker("window-a")).not.toBe(windows.worker("window-b"));
    expect(() => windows.require("window-a", south.instanceId)).toThrow(/another application instance/);
    windows.close("window-a");
    expect(windows.worker("window-b")).toBe("sync:window-b");
    expect(databases.pending(north.instanceId).map(command => command.payload)).toEqual(["north"]);
    windows.open("window-a", south.instanceId);
    windows.require("window-b", south.instanceId);
  });

  it("switches the mobile window without merging instance databases", () => {
    const databases = new InstanceDatabaseSet();
    const campus = { tenantId: "tenant-1", applicationCode: "academy", instanceId: "academy-campus001" };
    const branch = { tenantId: "tenant-1", applicationCode: "academy", instanceId: "academy-branch001" };
    databases.open(campus);
    databases.setAuthentication(campus.instanceId, "access");
    databases.enqueue(campus.instanceId, { commandId: "cmd-1", userId: "user-1", payload: "campus" });
    const windows = new DesktopWindows();
    windows.open("mobile", campus.instanceId);
    windows.close("mobile");
    databases.switchTo(branch);
    windows.open("mobile", branch.instanceId);
    windows.require("mobile", branch.instanceId);
    expect(() => windows.require("mobile", campus.instanceId)).toThrow(/another application instance/);
    expect(databases.pending(campus.instanceId).map(command => command.payload)).toEqual(["campus"]);
    expect(databases.pending(branch.instanceId)).toEqual([]);
  });

  it("blocks protected work when the instance session is restricted and does not reuse another instance", () => {
    const databases = new InstanceDatabaseSet();
    const north = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-north001" };
    const south = { tenantId: "tenant-1", applicationCode: "commerce", instanceId: "commerce-south001" };
    databases.open(north);
    databases.open(south);
    databases.setAuthentication(north.instanceId, "restricted");
    databases.setAuthentication(south.instanceId, "access");
    expect(() => databases.enqueue(north.instanceId, { commandId: "cmd-1", userId: "user-1", payload: "north" })).toThrow(/blocked/);
    databases.enqueue(south.instanceId, { commandId: "cmd-2", userId: "user-1", payload: "south" });
    databases.reconcile(north.instanceId, "rejected");
    expect(() => databases.enqueue(north.instanceId, { commandId: "cmd-3", userId: "user-1", payload: "later" })).toThrow(/blocked/);
    expect(databases.pending(south.instanceId).map(command => command.payload)).toEqual(["south"]);
  });
});
