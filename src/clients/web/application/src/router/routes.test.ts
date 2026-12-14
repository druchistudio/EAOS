import { describe, expect, it } from "vitest";
import { matchRoute } from "./routes";

describe("application routes", () => {
  it("matches the product entry and ignores a browser tenant query", () => {
    expect(matchRoute("/")).toEqual({ kind: "entry" });
    expect(matchRoute("/?tenantId=browser-tenant&connectionString=Server%3Dsecret")).toEqual({ kind: "entry" });
    expect(matchRoute("/app/products")).toEqual({ kind: "host-runtime", entityKey: "products", operation: "list" });
    expect(matchRoute("/app/products/edit/prd-1234")).toMatchObject({ kind: "host-runtime", operation: "edit", recordId: "prd-1234" });
  });

  it("matches application and instance routes", () => {
    expect(matchRoute("/applications/commerce")).toEqual({ kind: "application", applicationCode: "commerce" });
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/workspace")).toEqual({
      kind: "workspace",
      applicationCode: "commerce",
      instanceId: "dev-commerce-north"
    });
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/workspace?tenantId=browser-tenant&access_token=secret").kind).toBe("workspace");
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
    expect(matchRoute("/onboarding")).toEqual({ kind: "onboarding" });
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/launch")).toEqual({
      kind: "launch",
      applicationCode: "commerce",
      instanceId: "dev-commerce-north"
    });
    expect(matchRoute("/applications/commerce/instances/Bad_Id").kind).toBe("not-found");
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/commerce/products")).toEqual({
      kind: "commerce",
      applicationCode: "commerce",
      instanceId: "dev-commerce-north",
      section: "products"
    });
    expect(matchRoute("/applications/academy/instances/dev-academy-campus/commerce/products").kind).toBe("not-found");
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/commerce/pos").kind).toBe("not-found");
    expect(matchRoute("/applications/academy/instances/dev-academy-campus/app/classes")).toEqual({
      kind: "runtime",
      applicationCode: "academy",
      instanceId: "dev-academy-campus",
      entityKey: "classes",
      operation: "list"
    });
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/app/products/edit/prd-1234")).toMatchObject({
      kind: "runtime",
      operation: "edit",
      recordId: "prd-1234"
    });
    expect(matchRoute("/applications/commerce/instances/dev-commerce-north/app/products/edit/Bad_Id").kind).toBe("not-found");
  });
});
