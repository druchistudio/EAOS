import React, { useMemo, useState, type CSSProperties } from "react";
import { TreatmentStyles, treatmentStyle } from "./host";
import { ADMIN_TREATMENT_EVENT, ADMIN_TREATMENT_KEY, readTreatmentDocument, type TreatmentDocument } from "./persistence";
import { renderTreatment } from "./render";
import type { AdminOverrideKind, TreatmentDefinition, TreatmentMode } from "./types";

export interface AppliedAdminThemeValue {
  readonly mode: TreatmentMode;
  readonly page: string;
  readonly application: TreatmentDefinition;
  readonly overrides: Partial<Record<AdminOverrideKind, TreatmentDefinition>>;
}

const AppliedAdminContext = React.createContext<AppliedAdminThemeValue | null>(null);

export function AppliedAdminThemeProvider({
  value,
  children
}: {
  value: AppliedAdminThemeValue | null;
  children: React.ReactNode;
}) {
  return <AppliedAdminContext.Provider value={value}>{children}</AppliedAdminContext.Provider>;
}

export function useAppliedComponent(
  kind: "button" | "form" | "table" | "card" | "panel" | "dialog"
): { treatment: TreatmentDefinition; mode: TreatmentMode; page: string } | null {
  const value = React.useContext(AppliedAdminContext);
  if (!value) return null;
  const override = kind === "dialog" ? undefined : value.overrides[kind];
  return { treatment: override ?? value.application, mode: value.mode, page: value.page };
}

export function resolveAppliedTreatment(
  explicit: TreatmentDefinition | null | undefined,
  applied: { treatment: TreatmentDefinition; mode: TreatmentMode; page: string } | null,
  mode: TreatmentMode,
  page?: string
): { treatment: TreatmentDefinition | null; mode: TreatmentMode; page?: string } {
  if (explicit) return { treatment: explicit, mode, page };
  if (applied) return { treatment: applied.treatment, mode: applied.mode, page: applied.page };
  return { treatment: null, mode, page };
}

export function readAppliedAdminDocument() {
  if (typeof localStorage === "undefined" || localStorage.getItem(ADMIN_TREATMENT_KEY) === null) return null;
  const document = readTreatmentDocument("admin");
  return document.admin ? document : null;
}

export function resolveAdminShell(document: TreatmentDocument | null): {
  value: AppliedAdminThemeValue | null;
  scope: string | null;
  mode: TreatmentMode | null;
  style: CSSProperties | undefined;
} {
  const admin = document?.admin;
  if (!admin) return { value: null, scope: null, mode: null, style: undefined };
  const slot = admin.slots[admin.activeSlot];
  const page = slot.pageBackground[admin.mode];
  const rendered = renderTreatment({
    definition: slot.overrides.panel ?? slot.treatment,
    component: "panel",
    mode: admin.mode,
    viewport: "regular",
    pageColor: page
  });
  if (rendered.errors.length > 0) return { value: null, scope: null, mode: null, style: undefined };
  return {
    value: { mode: admin.mode, page, application: slot.treatment, overrides: slot.overrides },
    scope: rendered.scope,
    mode: admin.mode,
    style: { ...treatmentStyle(rendered.variables), "--vt-page": page } as CSSProperties
  };
}

export function useAppliedAdminShell(): {
  value: AppliedAdminThemeValue | null;
  scope: string | null;
  mode: TreatmentMode | null;
  style: CSSProperties | undefined;
} {
  const [version, setVersion] = useState(0);
  React.useEffect(() => {
    const refresh = () => setVersion((current) => current + 1);
    window.addEventListener(ADMIN_TREATMENT_EVENT, refresh);
    window.addEventListener("storage", refresh);
    return () => {
      window.removeEventListener(ADMIN_TREATMENT_EVENT, refresh);
      window.removeEventListener("storage", refresh);
    };
  }, []);
  return useMemo(() => resolveAdminShell(readAppliedAdminDocument()), [version]);
}

export function ApplicationThemeRoot({
  document,
  className,
  children,
  style,
  layoutTemplate
}: {
  document: TreatmentDocument | null;
  className?: string;
  children: React.ReactNode;
  style?: React.CSSProperties;
  layoutTemplate?: string;
}) {
  const shell = useMemo(() => resolveAdminShell(document), [document]);
  return (
    <AppliedAdminThemeProvider value={shell.value}>
      {shell.scope ? <TreatmentStyles /> : null}
      <div className={className} data-layout-template={layoutTemplate} data-vt-shell={shell.scope ?? undefined} data-vt-mode={shell.mode ?? undefined} style={{ ...shell.style, ...style }}>
        {children}
      </div>
    </AppliedAdminThemeProvider>
  );
}
