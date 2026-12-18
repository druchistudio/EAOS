import { act, render, screen, waitFor } from "@testing-library/react";
import { useEffect } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  APPEARANCE_SETTING_KEYS,
  USER_SETTINGS_CACHE_KEY,
  USER_SETTING_CATEGORIES,
  UserSettingsProvider,
  clearCachedUserSettings,
  useUserSettings,
  type UserSettingDto,
  type UserSettingsScope
} from "@eaos/ui/user-settings";

const scope: UserSettingsScope = { userId: "user-a", applicationCode: "commerce", instanceId: "instance-1" };

function dto(key: string, value: unknown, rowVersion = "rv-1"): UserSettingDto {
  return {
    id: 1,
    userId: scope.userId,
    category: USER_SETTING_CATEGORIES.appearance,
    settingKey: key,
    settingValue: value,
    schemaVersion: 1,
    createdAt: "2026-01-01T00:00:00.000Z",
    updatedAt: "2026-01-01T00:00:00.000Z",
    rowVersion
  };
}

function Probe({ onReady }: { onReady: (api: ReturnType<typeof useUserSettings>) => void }) {
  const settings = useUserSettings();
  useEffect(() => {
    onReady(settings);
  }, [settings, onReady]);
  return (
    <div>
      <span data-testid="typography">{String(settings.typographyScale)}</span>
      <span data-testid="zoom">{String(settings.interfaceZoom)}</span>
      <span data-testid="loading">{String(settings.loading)}</span>
      <span data-testid="dirty-typography">{String(settings.isDirty(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography))}</span>
      <span data-testid="status-typography">{settings.getMutationStatus(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography)}</span>
      <span data-testid="error">{settings.error ?? ""}</span>
    </div>
  );
}

describe("UserSettingsProvider lifecycle", () => {
  beforeEach(() => {
    localStorage.removeItem(USER_SETTINGS_CACHE_KEY);
    clearCachedUserSettings();
  });

  it("keeps a user edit made during hydration and does not reapply the older server value", async () => {
    let resolveHydration: (value: Response) => void = () => undefined;
    const hydration = new Promise<Response>((resolve) => {
      resolveHydration = resolve;
    });
    const puts: unknown[] = [];
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET" && url.includes("/user-settings") && !url.includes("/appearance/")) {
        return hydration;
      }
      if (method === "PUT") {
        const body = JSON.parse(String(init?.body ?? "{}"));
        puts.push(body);
        return jsonResponse(dto(APPEARANCE_SETTING_KEYS.typography, body.settingValue, "rv-2"));
      }
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );

    await waitFor(() => expect(api).not.toBeNull());
    await act(async () => {
      void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9);
    });
    expect(screen.getByTestId("typography").textContent).toBe("0.9");

    await act(async () => {
      resolveHydration(jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] }));
    });

    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));
    expect(screen.getByTestId("typography").textContent).toBe("0.9");
    await waitFor(() => expect(screen.getByTestId("dirty-typography").textContent).toBe("false"));
    expect(puts.at(-1)).toMatchObject({ settingValue: 0.9 });
  });

  it("coalesces rapid typography edits so the final value wins", async () => {
    const puts: number[] = [];
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] });
      if (method === "PUT") {
        const value = (JSON.parse(String(init?.body ?? "{}")) as { settingValue: number }).settingValue;
        puts.push(value);
        return jsonResponse(dto(APPEARANCE_SETTING_KEYS.typography, value, `rv-${puts.length}`));
      }
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    await act(async () => {
      await Promise.all([
        api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9),
        api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.8),
        api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 1.1)
      ]);
    });

    expect(screen.getByTestId("typography").textContent).toBe("1.1");
    expect(screen.getByTestId("dirty-typography").textContent).toBe("false");
    expect(puts.at(-1)).toBe(1.1);
  });

  it("keeps UI on the latest value when an in-flight older PUT completes after a newer edit", async () => {
    let releaseFirst: (() => void) | null = null;
    const puts: number[] = [];
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] });
      if (method === "PUT") {
        const value = (JSON.parse(String(init?.body ?? "{}")) as { settingValue: number }).settingValue;
        puts.push(value);
        if (value === 0.9) {
          await new Promise<void>((resolve) => { releaseFirst = resolve; });
        }
        return jsonResponse(dto(APPEARANCE_SETTING_KEYS.typography, value, `rv-${value}`));
      }
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    let first: Promise<void>;
    await act(async () => {
      first = api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9);
    });
    await waitFor(() => expect(releaseFirst).not.toBeNull());

    let second: Promise<void>;
    let third: Promise<void>;
    await act(async () => {
      second = api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.8);
      third = api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 1.1);
    });
    expect(screen.getByTestId("typography").textContent).toBe("1.1");

    await act(async () => {
      releaseFirst!();
      await Promise.allSettled([first!, second!, third!]);
    });

    expect(screen.getByTestId("typography").textContent).toBe("1.1");
    expect(puts.at(-1)).toBe(1.1);
    expect(screen.getByTestId("dirty-typography").textContent).toBe("false");
  });

  it("keeps the latest interface zoom across overlapping persists", async () => {
    let releaseFirst: (() => void) | null = null;
    const puts: number[] = [];
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.interfaceZoom, 100)] });
      if (method === "PUT") {
        const value = (JSON.parse(String(init?.body ?? "{}")) as { settingValue: number }).settingValue;
        puts.push(value);
        if (value === 90) {
          await new Promise<void>((resolve) => { releaseFirst = resolve; });
        }
        return jsonResponse(dto(APPEARANCE_SETTING_KEYS.interfaceZoom, value, `rv-${value}`));
      }
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    await act(async () => {
      void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom, 90);
    });
    await waitFor(() => expect(releaseFirst).not.toBeNull());
    await act(async () => {
      void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom, 125);
      void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom, 150);
    });
    expect(screen.getByTestId("zoom").textContent).toBe("150");

    await act(async () => {
      releaseFirst!();
    });
    await waitFor(() => expect(puts.at(-1)).toBe(150));
    expect(screen.getByTestId("zoom").textContent).toBe("150");
  });

  it("does not let refresh overwrite a dirty setting", async () => {
    let api: ReturnType<typeof useUserSettings> | null = null;
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] });
      if (method === "PUT") await new Promise(() => undefined);
      return jsonResponse({ settings: [] });
    });

    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    await act(async () => {
      void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9);
    });
    expect(screen.getByTestId("typography").textContent).toBe("0.9");

    await act(async () => {
      await api!.refresh();
    });
    expect(screen.getByTestId("typography").textContent).toBe("0.9");
  });

  it("debounces slider persistence to the final value", async () => {
    const puts: number[] = [];
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] });
      if (method === "PUT") {
        const value = (JSON.parse(String(init?.body ?? "{}")) as { settingValue: number }).settingValue;
        puts.push(value);
        return jsonResponse(dto(APPEARANCE_SETTING_KEYS.typography, value, `rv-${puts.length}`));
      }
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      await act(async () => {
        void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9, { persistDelayMs: 350 });
        void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.8, { persistDelayMs: 350 });
        void api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 1.1, { persistDelayMs: 350 });
      });
      expect(screen.getByTestId("typography").textContent).toBe("1.1");
      expect(puts).toEqual([]);

      await act(async () => {
        await vi.advanceTimersByTimeAsync(350);
      });
      expect(puts).toEqual([1.1]);
    } finally {
      vi.useRealTimers();
    }
  });

  it("retains the attempted value and surfaces an error when persistence fails", async () => {
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = (init?.method ?? "GET").toUpperCase();
      if (method === "GET") return jsonResponse({ settings: [dto(APPEARANCE_SETTING_KEYS.typography, 1.0)] });
      if (method === "PUT") return jsonResponse({ title: "Not found", detail: "instance-not-found" }, 404);
      return jsonResponse({ settings: [] });
    });

    let api: ReturnType<typeof useUserSettings> | null = null;
    render(
      <UserSettingsProvider scope={scope} hostUrl="http://localhost:5000" fetchImpl={fetchImpl as typeof fetch} enabled>
        <Probe onReady={(value) => { api = value; }} />
      </UserSettingsProvider>
    );
    await waitFor(() => expect(screen.getByTestId("loading").textContent).toBe("false"));

    await act(async () => {
      await expect(api!.setSetting(USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography, 0.9)).rejects.toThrow();
    });
    expect(screen.getByTestId("typography").textContent).toBe("0.9");
    expect(screen.getByTestId("status-typography").textContent).toBe("error");
    expect(screen.getByTestId("error").textContent).toMatch(/instance-not-found/i);
  });
});

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" }
  });
}
