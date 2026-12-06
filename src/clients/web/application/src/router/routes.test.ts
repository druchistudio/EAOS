import { describe, expect, it } from "vitest";
import { matchRoute } from "./routes";

describe("application routes", () => {
  it("matches the launcher and ignores a browser tenant query", () => {
    expect(matchRoute("/")).toEqual({ kind: "launcher" });
    expect(matchRoute("/?tenantId=browser-tenant&connectionString=Server%3Dsecret")).toEqual({ kind: "launcher" });
  });

  it("matches application and instance routes", () => {
    expect(matchRoute("/applications/commerce")).toEqual({ kind: "application", applicationCode: "commerce" });
    expect(matchRoute("/applications/academy/instances/dev-academy-campus")).toEqual({
      kind: "instance",
      applicationCode: "academy",
      instanceId: "dev-academy-campus"
    });
  });

  it("rejects unknown and studio routes", () => {
    expect(matchRoute("/applications/studio").kind).toBe("not-found");
    expect(matchRoute("/missing").kind).toBe("not-found");
    expect(matchRoute("/applications/commerce/checkout").kind).toBe("not-found");
    expect(matchRoute("/applications/commerce/instances/Bad_Id").kind).toBe("not-found");
  });
});
