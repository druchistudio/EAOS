import type { EntityFormPresentationMetadata, InformationBarChrome, OperationFormPresentation } from "@eaos/entity-workspace";
import { STUDIO_AUTHORING_ENTITY_ID } from "./studioAuthoringLaunch";

const studioAuthoringPresentation: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: operation("hidden", "hidden"),
  edit: operation("compact", "collapsible")
};

export function studioAuthoringPresentationForEntity(entityId: string): EntityFormPresentationMetadata | null {
  return entityId === STUDIO_AUTHORING_ENTITY_ID ? studioAuthoringPresentation : null;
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
