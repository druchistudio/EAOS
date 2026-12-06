import { describe, expect, it } from "vitest";
import {
  clearSelectedApplicationId,
  hostConfigurationMessage,
  readSelectedApplicationId,
  resolveEaosHostConfig,
  selectedApplicationStorageKey,
  writeSelectedApplicationId
} from "./eaosHostConfig";

describe("EAOS.Host URL configuration", () => {
  it("requires an address when neither the environment nor the launch profile provides one", () => {
    const config = resolveEaosHostConfig("  ", undefined);
    expect(config.baseUrl).toBe("");
    expect(config.problem).toBe("missing");
    expect(hostConfigurationMessage("missing")).toContain("VITE_EAOS_HOST_URL");
    expect(hostConfigurationMessage("missing")).not.toContain("browser");
  });

  it("uses an explicit host address ahead of the launch profile", () => {
    const config = resolveEaosHostConfig("http://host.test/", "http://localhost:5000");
    expect(config).toEqual({ baseUrl: "http://host.test" });
  });

  it("uses the launch profile address when the environment variable is unset", () => {
    const config = resolveEaosHostConfig(undefined, "http://localhost:5000");
    expect(config).toEqual({ baseUrl: "http://localhost:5000" });
  });

  it("rejects a non-http address", () => {
    const config = resolveEaosHostConfig("ftp://files.example", "http://localhost:5000");
    expect(config.problem).toBe("invalid");
    expect(config.baseUrl).toBe("");
    expect(hostConfigurationMessage("invalid")).toContain("not a valid http(s) address");
  });

  it("stores only the selected application id", () => {
    const values = new Map<string, string>();
    const storage = {
      getItem: (key: string) => values.get(key) ?? null,
      setItem: (key: string, value: string) => { values.set(key, value); },
      removeItem: (key: string) => { values.delete(key); }
    } as Storage;

    writeSelectedApplicationId(storage, "druchi-commerce");
    expect(readSelectedApplicationId(storage)).toBe("druchi-commerce");
    expect(values.size).toBe(1);
    expect(values.has(selectedApplicationStorageKey)).toBe(true);
    expect(JSON.stringify([...values.values()])).not.toContain("plugins");
    clearSelectedApplicationId(storage);
    expect(readSelectedApplicationId(storage)).toBe("");
  });
});
