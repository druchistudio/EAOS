import { beforeEach, describe, expect, it } from "vitest";
import {
  INTERFACE_ZOOM,
  USER_SETTINGS_CACHE_KEY,
  appearanceFromSettings,
  clearCachedUserSettings,
  interfaceZoomStyle,
  isInterfaceZoom,
  normalizeInterfaceZoom,
  readCachedUserSettings,
  writeCachedUserSettings,
  type UserSettingDto,
  type UserSettingsScope
} from "@eaos/ui/user-settings";
import { DEFAULT_PANEL_PREFERENCES, FAVOURITES_KEY, favouriteScope, readFavourites, updatePanel } from "./store";

const scope: UserSettingsScope = { userId: "user-a", applicationCode: "commerce", instanceId: "instance-1" };

describe("user settings contracts and cache", () => {
  beforeEach(() => {
    localStorage.removeItem(USER_SETTINGS_CACHE_KEY);
    localStorage.removeItem(FAVOURITES_KEY);
  });

  it("accepts zoom contract values and rejects out-of-range steps", () => {
    expect(INTERFACE_ZOOM).toMatchObject({ minimum: 50, maximum: 200, increment: 5, defaultValue: 100 });
    for (const zoom of [50, 55, 75, 90, 95, 100, 125, 150, 175, 195, 200]) {
      expect(isInterfaceZoom(zoom)).toBe(true);
    }
    expect(isInterfaceZoom(45)).toBe(false);
    expect(isInterfaceZoom(49)).toBe(false);
    expect(isInterfaceZoom(51)).toBe(false);
    expect(isInterfaceZoom(92)).toBe(false);
    expect(isInterfaceZoom(127)).toBe(false);
    expect(isInterfaceZoom(201)).toBe(false);
    expect(isInterfaceZoom(205)).toBe(false);
    expect(normalizeInterfaceZoom(92)).toBe(90);
    expect(normalizeInterfaceZoom(undefined)).toBe(INTERFACE_ZOOM.defaultValue);
    expect(interfaceZoomStyle(150).zoom).toBe(1.5);
    expect(interfaceZoomStyle(150)["--eaos-interface-zoom"]).toBe("1.5");
  });

  it("applies shell zoom style for the verification matrix values", () => {
    for (const zoom of [50, 75, 90, 100, 110, 120, 125, 150, 175, 200]) {
      const style = interfaceZoomStyle(zoom);
      expect(style.zoom).toBe(zoom / 100);
      expect(style["--eaos-interface-zoom"]).toBe(String(zoom / 100));
    }
  });

  it("documents zoom-compensated shell geometry in shared CSS", async () => {
    const fsModule = await import("node:" + "fs") as { readFileSync(path: string, encoding: "utf8"): string };
    const cwd = (globalThis as unknown as { process: { cwd(): string } }).process.cwd();
    const css = fsModule.readFileSync(`${cwd}/../../../shared/frontend/ui/src/universal-admin-shell.css`, "utf8");
    expect(css).toContain("calc(100dvh / var(--eaos-interface-zoom, 1))");
    expect(css).toContain("calc(100vw / var(--eaos-interface-zoom, 1))");
    expect(css).toContain(".info-setting-action");
  });

  it("scopes cache by user and instance and clears on logout helper", () => {
    const setting = dto("appearance", "interface.zoom", 125);
    writeCachedUserSettings(scope, [setting]);
    expect(readCachedUserSettings(scope)?.settings).toHaveLength(1);
    expect(readCachedUserSettings({ ...scope, userId: "user-b" })).toBeNull();
    expect(readCachedUserSettings({ ...scope, applicationCode: "academy", instanceId: "instance-academy" })).toBeNull();
    clearCachedUserSettings(scope);
    expect(readCachedUserSettings(scope)).toBeNull();
  });

  it("keeps typography and interface zoom independent in appearance mapping", () => {
    const mapped = appearanceFromSettings([
      dto("appearance", "theme.mode", "dark"),
      dto("appearance", "theme", "eaos-admin-default"),
      dto("appearance", "typography", 1.2),
      dto("appearance", "interface.zoom", 90)
    ]);
    expect(mapped).toMatchObject({
      appearanceMode: "dark",
      themeId: "eaos-admin-default",
      typographyScale: 1.2,
      interfaceZoom: 90
    });
    expect(DEFAULT_PANEL_PREFERENCES.interfaceZoom).toBe(100);
    updatePanel(favouriteScope("user-a", "commerce", "instance-1"), { interfaceZoom: 150, appearanceMode: "system" });
    expect(readFavourites(favouriteScope("user-a", "commerce", "instance-1")).panel).toMatchObject({
      interfaceZoom: 150,
      appearanceMode: "system"
    });
    updatePanel(favouriteScope("user-a", "commerce", "instance-1"), { typographyScale: 1.8 });
    expect(readFavourites(favouriteScope("user-a", "commerce", "instance-1")).panel).toMatchObject({
      interfaceZoom: 150,
      typographyScale: 1.8
    });
  });

  it("isolates commerce and academy zoom caches per user", () => {
    const commerce = favouriteScope("user-a", "commerce", "instance-commerce");
    const academy = favouriteScope("user-a", "academy", "instance-academy");
    writeCachedUserSettings(
      { userId: "user-a", applicationCode: "commerce", instanceId: "instance-commerce" },
      [dto("appearance", "interface.zoom", 90)]
    );
    writeCachedUserSettings(
      { userId: "user-a", applicationCode: "academy", instanceId: "instance-academy" },
      [dto("appearance", "interface.zoom", 125)]
    );
    writeCachedUserSettings(
      { userId: "user-b", applicationCode: "commerce", instanceId: "instance-commerce" },
      [dto("appearance", "interface.zoom", 150)]
    );
    expect(readCachedUserSettings({ userId: "user-a", applicationCode: "commerce", instanceId: "instance-commerce" })?.settings[0]?.settingValue).toBe(90);
    expect(readCachedUserSettings({ userId: "user-a", applicationCode: "academy", instanceId: "instance-academy" })?.settings[0]?.settingValue).toBe(125);
    expect(readCachedUserSettings({ userId: "user-b", applicationCode: "commerce", instanceId: "instance-commerce" })?.settings[0]?.settingValue).toBe(150);
    updatePanel(commerce, { interfaceZoom: 90 });
    updatePanel(academy, { interfaceZoom: 125 });
    expect(readFavourites(commerce).panel.interfaceZoom).toBe(90);
    expect(readFavourites(academy).panel.interfaceZoom).toBe(125);
  });
});

function dto(category: string, settingKey: string, settingValue: unknown): UserSettingDto {
  return {
    id: 1,
    userId: "user-a",
    category,
    settingKey,
    settingValue,
    schemaVersion: 1,
    createdAt: new Date().toISOString(),
    updatedAt: new Date().toISOString(),
    rowVersion: "AAAA"
  };
}
