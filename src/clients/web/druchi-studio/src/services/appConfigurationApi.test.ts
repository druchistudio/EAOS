import { describe, expect, it } from "vitest";
import { ApiClient, ApiClientError } from "@eaos/api-client";
import { createAppConfigurationApi } from "./appConfigurationApi";

interface CapturedRequest {
  url: string;
  method: string;
  headers: Headers;
  body?: string;
}

function clientWith(handler: (request: CapturedRequest) => Response | Promise<Response>) {
  const calls: CapturedRequest[] = [];
  const fetchImpl: typeof fetch = async (input, init) => {
    const request = {
      url: String(input),
      method: init?.method ?? "GET",
      headers: new Headers(init?.headers),
      body: typeof init?.body === "string" ? init.body : undefined
    };
    calls.push(request);
    return handler(request);
  };
  return { calls, api: createAppConfigurationApi(new ApiClient({ baseUrl: "http://saas.test", fetch: fetchImpl })) };
}

function json(body: unknown, status = 200, headers: Record<string, string> = {}) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json", ...headers }
  });
}

const record = {
  id: "11111111-1111-4111-8111-111111111111",
  ownerType: "Platform",
  scopeType: "Application",
  key: "studio.theme.mode",
  valueType: "String",
  value: "dark",
  secretReferenceConfigured: false,
  schemaVersion: 1,
  status: "Active",
  eTag: "\"AQIDBAUGBwg=\"",
  label: "Theme mode",
  updatedAtUtc: "2026-11-22T00:00:00+00:00"
};

describe("AppConfiguration API client", () => {
  it("lists, reads, creates, updates and deprecates with the SaaS Management contract", async () => {
    const { calls, api } = clientWith(request => {
      if (request.method === "GET" && request.url.includes("?"))
        return json({ items: [record], ownerScopes: [], page: 1, pageSize: 25, totalCount: 1 });
      if (request.method === "POST" && request.url.endsWith("/deprecate"))
        return json({ ...record, status: "Deprecated", eTag: "\"CQIDBAUGBwg=\"" }, 200, { ETag: "\"CQIDBAUGBwg=\"" });
      if (request.method === "POST")
        return json(record, 201, { ETag: "\"AQIDBAUGBwg=\"" });
      if (request.method === "PUT")
        return json({ ...record, value: "light", eTag: "\"BQIDBAUGBwg=\"" }, 200, { ETag: "\"BQIDBAUGBwg=\"" });
      return json(record, 200, { ETag: "\"AQIDBAUGBwg=\"" });
    });

    await api.getConfigurations({ search: "theme", scopeType: "Application", status: "Active", page: 2, pageSize: 25 });
    await api.getConfiguration(record.id);
    await api.createConfiguration({ scopeType: "Application", key: "studio.theme.mode", valueType: "String", value: "dark", schemaVersion: 1, label: "Theme mode" });
    await api.updateConfiguration(record.id, { scopeType: "Application", key: "studio.theme.mode", valueType: "String", value: "light", schemaVersion: 2, label: "Theme mode" }, record.eTag);
    await api.deprecateConfiguration(record.id, record.eTag);

    expect(calls.map(call => `${call.method} ${new URL(call.url).pathname}${new URL(call.url).search}`)).toEqual([
      "GET /api/v1/app-configurations?search=theme&scopeType=Application&status=Active&page=2&pageSize=25",
      `GET /api/v1/app-configurations/${record.id}`,
      "POST /api/v1/app-configurations",
      `PUT /api/v1/app-configurations/${record.id}`,
      `POST /api/v1/app-configurations/${record.id}/deprecate`
    ]);
    expect(calls[2].headers.get("If-Match")).toBeNull();
    expect(calls[2].headers.get("Content-Type")).toBe("application/json");
    expect(calls[2].headers.get("Accept")).toBe("application/json");
    expect(calls[2].body).not.toContain("ownerId");
    expect(calls[2].body).not.toContain("tenantId");
    expect(JSON.parse(calls[2].body ?? "{}")).toMatchObject({ value: "dark", schemaVersion: 1 });
    expect(calls[3].headers.get("If-Match")).toBe(record.eTag);
    expect(calls[4].headers.get("If-Match")).toBe(record.eTag);
    expect(calls[4].body).toBeUndefined();
  });

  it("parses problem details and network failures", async () => {
    const cases = [
      { status: 401, code: "AUTHENTICATION_REQUIRED" },
      { status: 409, code: "CONFIGURATION_KEY_CONFLICT" },
      { status: 412, code: "STALE_ROW_VERSION" },
      { status: 428, code: "PRECONDITION_REQUIRED" },
      { status: 501, code: "FEATURE_NOT_ENABLED" }
    ];
    for (const item of cases) {
      const { api } = clientWith(() => json({
        type: `urn:eaos:problem:${item.code}`,
        title: "Problem",
        status: item.status,
        detail: "Safe detail",
        code: item.code,
        correlationId: "corr-test",
        traceId: "trace-test",
        errors: [{ field: "key", code: "KEY_INVALID", message: "Key is invalid." }]
      }, item.status));
      const error = await api.getConfigurations().catch(caught => caught);
      expect(error).toBeInstanceOf(ApiClientError);
      expect(error.status).toBe(item.status);
      expect(error.code).toBe(item.code);
      expect(error.correlationId).toBe("corr-test");
      expect(error.traceId).toBe("trace-test");
      expect(error.errors[0].field).toBe("key");
    }

    const { api } = clientWith(() => { throw new TypeError("offline"); });
    const network = await api.getConfiguration(record.id).catch(caught => caught);
    expect(network).toMatchObject({ network: true, code: "NETWORK_FAILURE", status: 0 });
  });

  it("calls the platform fetch with its global receiver", async () => {
    const original = globalThis.fetch;
    let receiver: unknown;
    globalThis.fetch = function (this: unknown) {
      receiver = this;
      return Promise.resolve(json({ items: [], ownerScopes: [], page: 1, pageSize: 1, totalCount: 0 }));
    } as typeof fetch;
    try {
      await new ApiClient({ baseUrl: "http://saas.test" }).send({ method: "GET", path: "/api/v1/app-configurations" });
      expect(receiver).toBe(globalThis);
    } finally {
      globalThis.fetch = original;
    }
  });
});
