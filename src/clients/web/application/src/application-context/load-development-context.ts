import { ApiClient, ApiClientError } from "@eaos/api-client";
import type { DevelopmentCatalogue } from "./contracts";
import { parseDevelopmentCatalogue } from "./parse-development-context";

export async function loadDevelopmentContext(options: {
  hostUrl: string;
  fetchImpl?: typeof fetch;
}): Promise<DevelopmentCatalogue> {
  const client = new ApiClient({
    baseUrl: options.hostUrl,
    fetch: options.fetchImpl
  });
  try {
    const response = await client.send<unknown>({
      method: "GET",
      path: "/api/v1/development/application-context"
    });
    return parseDevelopmentCatalogue(response.body);
  } catch (error) {
    if (error instanceof ApiClientError && error.network) {
      throw new Error("The EAOS application host could not be reached. Development context is available only from that server.");
    }
    throw error;
  }
}
