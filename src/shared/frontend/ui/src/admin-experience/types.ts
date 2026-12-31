/**
 * Contract types of the governed Admin Experience catalogue.
 * They mirror the server contract in EAOS.SaaSManagement/AdminExperience and add no behavior.
 */

export type AdminAssetType = "AdminTemplate" | "Theme" | "VisualTreatment" | "Element" | "Block" | "Section" | "PageTemplate" | "WebsiteTemplate";
export type AdminAssetSegment = "admin-templates" | "themes" | "treatments" | "elements" | "blocks" | "sections" | "page-templates" | "website-templates";
export type AdminVersionStatus = "Draft" | "Submitted" | "ValidationFailed" | "Validated" | "Published" | "Deprecated" | "Retired";
export type AdminScopeKind = "Platform" | "Applications" | "Restricted";

export interface AdminFieldError {
  readonly field: string;
  readonly code: string;
  readonly message: string;
}

export interface AdminAssetRef {
  readonly assetKey: string;
  readonly versionId?: string | null;
}

export interface AdminPublicationScope {
  readonly kind: AdminScopeKind;
  readonly values: readonly string[];
}

export interface AdminAssetVersionView {
  readonly assetType: AdminAssetType;
  readonly assetKey: string;
  readonly versionId: string;
  readonly version: string;
  readonly status: AdminVersionStatus;
  readonly name: string;
  readonly description: string;
  readonly checksum: string;
  readonly document: Record<string, unknown>;
  readonly runtimeMin: string;
  readonly runtimeMaxMajor: number;
  readonly scope: AdminPublicationScope;
  readonly references: readonly { readonly assetType: AdminAssetType; readonly assetKey: string; readonly versionId: string }[];
  readonly publishedAtUtc?: string | null;
  readonly replacementVersionId?: string | null;
}

export interface AdminApplicationPolicy {
  readonly applicationCode: string;
  readonly defaultTemplate?: AdminAssetRef | null;
  readonly defaultTheme?: AdminAssetRef | null;
  readonly allowedTemplates: readonly AdminAssetRef[];
  readonly allowedThemes: readonly AdminAssetRef[];
  readonly allowedTreatments: readonly AdminAssetRef[];
  readonly allowTenantTemplateSelection: boolean;
  readonly allowTenantThemeSelection: boolean;
  readonly allowTenantThemeCustomization: boolean;
  readonly allowTenantTreatmentCustomization: boolean;
  readonly allowUserOverride: boolean;
  readonly eTag: string;
}

export interface AdminDiagnostic {
  readonly code: string;
  readonly layer: string;
  readonly message: string;
}

export interface AdminEffectiveAsset {
  readonly assetType: AdminAssetType;
  readonly assetKey: string;
  readonly versionId?: string | null;
  readonly version?: string | null;
  readonly source: string;
  readonly checksum?: string | null;
  readonly status?: string | null;
}

/** Tenant-side overrides. Typography has one global multiplier and nothing else. */
export interface AdminThemeOverrides {
  readonly typographyScale?: number;
  readonly density?: "compact" | "comfortable" | "spacious";
  readonly colors?: { readonly primary?: string; readonly accent?: string };
}

export interface AdminTreatmentOverrides {
  readonly mode?: "light" | "dark";
  readonly activeSlot?: "a" | "b";
}

export interface AdminEffectiveExperience {
  readonly template: AdminEffectiveAsset;
  readonly layoutTemplateId: string;
  readonly theme: AdminEffectiveAsset;
  readonly treatment?: AdminEffectiveAsset | null;
  readonly themeOverrides?: AdminThemeOverrides | null;
  readonly treatmentOverrides?: AdminTreatmentOverrides | null;
  readonly diagnostics: readonly AdminDiagnostic[];
}

export interface AdminCatalogue {
  readonly applicationCode: string;
  readonly policy?: AdminApplicationPolicy | null;
  readonly items: readonly AdminAssetVersionView[];
  readonly eTag: string;
}

export interface AdminProblem {
  readonly status: number;
  readonly code: string;
  readonly title: string;
  readonly detail: string;
  readonly errors: readonly AdminFieldError[];
}

/** One version as the management API returns it. It carries the row ETag for conditional writes. */
export interface AdminVersionDto {
  readonly versionId: string;
  readonly assetType: AdminAssetType;
  readonly assetKey: string;
  readonly version: string;
  readonly status: AdminVersionStatus;
  readonly name: string;
  readonly description: string;
  readonly checksum: string;
  readonly schemaVersion: number;
  readonly compatibility: { readonly runtimeMin: string; readonly runtimeMaxMajor: number };
  readonly references: readonly { readonly assetType: AdminAssetType; readonly assetKey: string; readonly versionId: string }[];
  readonly scope?: { readonly kind: AdminScopeKind; readonly values: readonly string[] } | null;
  readonly baseVersionId?: string | null;
  readonly validationSummary?: string | null;
  readonly createdBy: string;
  readonly createdAtUtc: string;
  readonly updatedAtUtc: string;
  readonly submittedBy?: string | null;
  readonly publishedBy?: string | null;
  readonly publishedAtUtc?: string | null;
  readonly deprecatedAtUtc?: string | null;
  readonly retiredAtUtc?: string | null;
  readonly replacementVersionId?: string | null;
  readonly eTag: string;
  readonly document?: Record<string, unknown> | null;
}

export interface AdminAssetSummary {
  readonly assetType: AdminAssetType;
  readonly assetKey: string;
  readonly name: string;
  readonly description: string;
  readonly versionCount: number;
  readonly latestPublished?: AdminVersionDto | null;
  readonly openDraft?: AdminVersionDto | null;
  readonly updatedAtUtc: string;
}

export interface AdminAssetDetail {
  readonly assetType: AdminAssetType;
  readonly assetKey: string;
  readonly name: string;
  readonly description: string;
  readonly createdBy: string;
  readonly createdAtUtc: string;
  readonly versions: readonly AdminVersionDto[];
}

export interface AdminValidationReport {
  readonly ok: boolean;
  readonly issues: readonly { readonly path: string; readonly code: string; readonly message: string; readonly severity: string }[];
  readonly version: AdminVersionDto;
}