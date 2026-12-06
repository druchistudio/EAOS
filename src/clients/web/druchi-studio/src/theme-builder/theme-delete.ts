/**
 * Session deletion rules for the in-memory Theme Designer catalogue.
 * There is no persistent reference graph. Application assignments, published
 * theme references, theme-family links, and other platform dependencies are
 * not known here. A future persistent catalogue must reject deletion while
 * any of those references exist.
 */
export const SESSION_FALLBACK_THEME_ID = "eaos-admin-default";

export type SessionOperation = "import" | "delete" | null;

export interface SessionThemeRef {
  readonly themeId: string;
  readonly themeName: string;
  readonly ownerType: "eaos" | "tenant";
}

export interface DeletionDecision {
  readonly allowed: boolean;
  readonly reason: string;
}

export function deletionDecision(
  theme: SessionThemeRef,
  themes: readonly Pick<SessionThemeRef, "themeId">[],
  runtimeThemeId: string,
  operation: SessionOperation
): DeletionDecision {
  if (operation === "import") {
    return { allowed: false, reason: "Deletion is paused while import is using this session." };
  }
  if (operation === "delete") {
    return { allowed: false, reason: "Deletion is already in progress." };
  }
  if (themes.length < 2) {
    return { allowed: false, reason: "Keep at least one theme definition. The last theme cannot be deleted." };
  }
  if (theme.ownerType === "tenant") {
    return { allowed: false, reason: "Tenant-owned themes cannot be deleted in this session." };
  }
  if (theme.themeId === SESSION_FALLBACK_THEME_ID) {
    return { allowed: false, reason: "The EAOS Admin default theme is the session fallback and cannot be deleted." };
  }
  if (theme.themeId === runtimeThemeId) {
    return { allowed: false, reason: "This theme is the active Admin runtime theme and cannot be deleted while Settings uses it." };
  }
  return { allowed: true, reason: "Delete this draft after confirmation. This removes the session draft only." };
}

/** Picks a theme that still exists. The session fallback wins when it remains. */
export function themeAfterDeletion<T extends { themeId: string }>(remaining: readonly T[]): T | null {
  return remaining.find((item) => item.themeId === SESSION_FALLBACK_THEME_ID) ?? remaining[0] ?? null;
}
