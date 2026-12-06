export interface ApiProblem {
  type?: string;
  title: string;
  status: number;
  detail?: string;
  instance?: string;
  code?: string;
  traceId?: string;
  correlationId?: string;
  errors?: ApiFieldError[];
}

export interface ApiFieldError {
  field: string;
  code: string;
  message: string;
}

export interface ApiRequest {
  method: "GET" | "POST" | "PUT" | "DELETE";
  path: string;
  query?: Record<string, string | number | undefined>;
  body?: unknown;
  ifMatch?: string;
  signal?: AbortSignal;
  correlationId?: string;
}

export interface ApiResponse<T> {
  status: number;
  body: T;
  etag?: string;
  correlationId?: string;
}

export interface ApiClientOptions {
  baseUrl: string;
  fetch?: typeof fetch;
  createCorrelationId?: () => string;
}

export class ApiClientError extends Error {
  readonly status: number;
  readonly code: string;
  readonly title: string;
  readonly detail?: string;
  readonly correlationId?: string;
  readonly traceId?: string;
  readonly errors: ApiFieldError[];
  readonly network: boolean;
  readonly aborted: boolean;

  constructor(init: {
    message: string;
    status: number;
    code: string;
    title: string;
    detail?: string;
    correlationId?: string;
    traceId?: string;
    errors?: ApiFieldError[];
    network?: boolean;
    aborted?: boolean;
  }) {
    super(init.message);
    this.name = "ApiClientError";
    this.status = init.status;
    this.code = init.code;
    this.title = init.title;
    this.detail = init.detail;
    this.correlationId = init.correlationId;
    this.traceId = init.traceId;
    this.errors = init.errors ?? [];
    this.network = init.network ?? false;
    this.aborted = init.aborted ?? false;
  }
}

export class ApiClient {
  private readonly baseUrl: string;
  private readonly fetchImpl: typeof fetch;
  private readonly createCorrelationId: () => string;

  constructor(options: ApiClientOptions) {
    this.baseUrl = options.baseUrl.replace(/\/$/, "");
    this.fetchImpl = options.fetch ?? fetch.bind(globalThis);
    this.createCorrelationId = options.createCorrelationId ?? createCorrelationId;
  }

  async send<T>(request: ApiRequest): Promise<ApiResponse<T>> {
    const url = new URL(request.path, `${this.baseUrl}/`);
    for (const [key, value] of Object.entries(request.query ?? {})) {
      if (value !== undefined && value !== "")
        url.searchParams.set(key, String(value));
    }

    const correlationId = request.correlationId ?? this.createCorrelationId();
    const headers = new Headers();
    headers.set("Accept", "application/json");
    headers.set("X-Correlation-Id", correlationId);
    if (request.body !== undefined)
      headers.set("Content-Type", "application/json");
    if (request.ifMatch)
      headers.set("If-Match", request.ifMatch);

    let response: Response;
    try {
      response = await this.fetchImpl(url, {
        method: request.method,
        headers,
        body: request.body === undefined ? undefined : JSON.stringify(request.body),
        signal: request.signal
      });
    } catch (error) {
      if (isAbortError(error)) {
        throw new ApiClientError({
          message: "The request was cancelled.",
          status: 0,
          code: "REQUEST_CANCELLED",
          title: "Request cancelled",
          aborted: true
        });
      }
      throw new ApiClientError({
        message: "The SaaS Management API could not be reached.",
        status: 0,
        code: "NETWORK_FAILURE",
        title: "Network failure",
        network: true
      });
    }

    const responseCorrelation = response.headers.get("X-Correlation-Id") ?? correlationId;
    const payload = await readBody(response);
    if (response.ok) {
      return {
        status: response.status,
        body: payload as T,
        etag: response.headers.get("ETag") ?? undefined,
        correlationId: responseCorrelation
      };
    }

    const problem = asProblem(payload, response.status);
    throw new ApiClientError({
      message: problem.detail || problem.title || "The request could not be completed.",
      status: response.status,
      code: problem.code || fallbackCode(response.status),
      title: problem.title || fallbackTitle(response.status),
      detail: problem.detail,
      correlationId: problem.correlationId || responseCorrelation,
      traceId: problem.traceId,
      errors: problem.errors ?? []
    });
  }
}

export function isRequestCancelled(error: unknown): boolean {
  if (!error || typeof error !== "object")
    return false;
  const candidate = error as { name?: string; aborted?: boolean };
  return candidate.aborted === true || candidate.name === "AbortError";
}

export function createCorrelationId(): string {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function")
    return crypto.randomUUID();
  return `corr-${Date.now()}`;
}

async function readBody(response: Response): Promise<unknown> {
  if (response.status === 204)
    return undefined;
  const text = await response.text();
  if (!text)
    return undefined;
  try {
    return JSON.parse(text) as unknown;
  } catch {
    return undefined;
  }
}

function asProblem(payload: unknown, status: number): ApiProblem {
  if (!payload || typeof payload !== "object")
    return { title: fallbackTitle(status), status };
  const record = payload as Record<string, unknown>;
  return {
    type: asString(record.type),
    title: asString(record.title) || fallbackTitle(status),
    status: typeof record.status === "number" ? record.status : status,
    detail: asString(record.detail),
    instance: asString(record.instance),
    code: asString(record.code),
    traceId: asString(record.traceId),
    correlationId: asString(record.correlationId),
    errors: Array.isArray(record.errors) ? record.errors.flatMap(asFieldError) : undefined
  };
}

function asFieldError(value: unknown): ApiFieldError[] {
  if (!value || typeof value !== "object")
    return [];
  const record = value as Record<string, unknown>;
  const field = asString(record.field);
  const code = asString(record.code);
  const message = asString(record.message);
  if (!field || !code || !message)
    return [];
  return [{ field, code, message }];
}

function asString(value: unknown): string | undefined {
  return typeof value === "string" ? value : undefined;
}

function isAbortError(error: unknown): boolean {
  return error instanceof DOMException && error.name === "AbortError"
    || (error instanceof Error && error.name === "AbortError");
}

function fallbackCode(status: number): string {
  switch (status) {
    case 401: return "AUTHENTICATION_REQUIRED";
    case 403: return "ACCESS_DENIED";
    case 404: return "CONFIGURATION_NOT_FOUND";
    case 409: return "CONFIGURATION_KEY_CONFLICT";
    case 412: return "STALE_ROW_VERSION";
    case 428: return "PRECONDITION_REQUIRED";
    case 501: return "FEATURE_NOT_ENABLED";
    default: return status >= 500 ? "UNEXPECTED_FAILURE" : "REQUEST_FAILED";
  }
}

function fallbackTitle(status: number): string {
  switch (status) {
    case 401: return "Authentication required";
    case 403: return "Access denied";
    case 404: return "Configuration not found";
    case 409: return "Configuration conflict";
    case 412: return "Precondition failed";
    case 428: return "Precondition required";
    case 501: return "Feature not enabled";
    default: return status >= 500 ? "Unexpected failure" : "Request failed";
  }
}

export interface AppConfigurationEntry {
  id: string;
  ownerType: "Platform" | "Product" | "Tenant";
  ownerId: string;
  key: string;
  valueType: "String" | "Number" | "Boolean" | "Json";
  value: unknown;
  schemaVersion: number;
  rowVersion?: string;
}
