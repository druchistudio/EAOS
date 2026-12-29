import type { EntityFormPresentationMetadata, InformationBarChrome, OperationFormPresentation } from "@eaos/entity-workspace";

export const MODELS_WORKSPACE_ENTITY_ID = "Models";
export const MODELS_STABLE_ENTITY_ID = "models";

const modelsFormPresentation: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: operation("hidden", "hidden"),
  edit: operation("compact", "collapsible")
};

export function formPresentationForEntity(entityId: string): EntityFormPresentationMetadata | null {
  return entityId === MODELS_WORKSPACE_ENTITY_ID || entityId === MODELS_STABLE_ENTITY_ID
    ? modelsFormPresentation
    : null;
}

function operation(informationBar: InformationBarChrome, mobileInformationBar: InformationBarChrome): OperationFormPresentation {
  return {
    mode: "workspace",
    target: "auto",
    reusePolicy: "reuse-workspace",
    chrome: { sidebar: "hidden", applicationHeader: "compact", informationBar, breadcrumb: "visible", workspaceTabs: "visible" },
    window: { state: "maximized", sizeProfile: "large", resizable: true, rememberState: false },
    mobile: { presentation: "full-screen", informationBar: mobileInformationBar, actions: "sticky-bottom" },
    platformOverrides: { mobile: { chrome: { breadcrumb: "hidden", workspaceTabs: "hidden" } } }
  };
}
