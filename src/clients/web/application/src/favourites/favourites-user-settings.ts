import { USER_SETTING_CATEGORIES, type FavouriteSettingValue } from "@eaos/ui/runtime";
import type { FavouriteDocument, FavouriteEntry, FavouriteGroup } from "./store";

export const FAVOURITES_SETTING_KEY = "shortcuts";

export function favouritesToSetting(document: FavouriteDocument): FavouriteSettingValue {
  const items = [
    ...document.tasks.map((entry) => ({ type: "task" as const, reference: entry.path || entry.id })),
    ...document.reports.map((entry) => ({ type: "report" as const, reference: entry.path || entry.id }))
  ];
  return { items };
}

export function settingToFavourites(value: FavouriteSettingValue, current: FavouriteDocument): FavouriteDocument {
  const tasks: FavouriteEntry[] = [];
  const reports: FavouriteEntry[] = [];
  for (const item of value.items) {
    const entry: FavouriteEntry = {
      id: `${item.type}:${item.reference}`,
      title: item.reference.split("/").filter(Boolean).at(-1) ?? item.reference,
      path: item.reference.startsWith("/") ? item.reference : `/${item.reference}`
    };
    if (item.type === "report") reports.push(entry);
    else tasks.push(entry);
  }
  return {
    ...current,
    tasks,
    reports
  };
}

export function favouritesCategory(): string {
  return USER_SETTING_CATEGORIES.favourites;
}

export type { FavouriteGroup };
