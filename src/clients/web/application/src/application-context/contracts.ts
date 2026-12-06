export type TenantApplicationCode = "commerce" | "academy";

export interface DevelopmentInstance {
  readonly instanceId: string;
  readonly firmId: string;
  readonly firmName: string;
  readonly label: string;
  readonly source: "development-fixture";
  readonly databaseIsolation: "isolated-instance-database-not-provisioned";
}

export interface DevelopmentApplication {
  readonly code: TenantApplicationCode;
  readonly name: string;
  readonly businessFunctionalityImplemented: false;
  readonly instances: readonly DevelopmentInstance[];
}

export interface DevelopmentCatalogue {
  readonly resolution: "development-only";
  readonly authoritativeSource: "server-configuration";
  readonly productionAuthentication: "not-implemented";
  readonly tenant: {
    readonly id: string;
    readonly displayName: string;
  };
  readonly applications: readonly DevelopmentApplication[];
}

export interface ActiveApplicationContext {
  readonly resolution: DevelopmentCatalogue["resolution"];
  readonly authoritativeSource: DevelopmentCatalogue["authoritativeSource"];
  readonly productionAuthentication: DevelopmentCatalogue["productionAuthentication"];
  readonly tenant: DevelopmentCatalogue["tenant"];
  readonly application: DevelopmentApplication | null;
  readonly firm: { readonly id: string; readonly name: string } | null;
  readonly instance: DevelopmentInstance | null;
  readonly instanceProblem: "none" | "not-selected" | "unknown" | "different-application";
}

export function isTenantApplicationCode(value: string): value is TenantApplicationCode {
  return value === "commerce" || value === "academy";
}

export function isStableIdentifier(value: string): boolean {
  return /^[a-z0-9][a-z0-9-]{2,63}$/.test(value) && !value.startsWith("-");
}
