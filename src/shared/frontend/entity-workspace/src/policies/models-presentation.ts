import type { EntityFormPresentationMetadata, InformationBarChrome, OperationFormPresentation } from "../presentation/model";

/**
 * Presentation policy for Studio entity authoring and the reserved Models presentation aliases.
 * This is not an entity definition. It has no fields, permissions, or persistence.
 * Studio New Entity and Edit Entity use STUDIO_ENTITY_AUTHORING_ID, which is not a production entity id.
 * The server twin is EAOS.Contracts.Metadata.ModelsFormPresentationPolicy.
 */
export const MODELS_WORKSPACE_ENTITY_ID = "Models";

/** Stable entity id required by the metadata identifier rules when a production entity definition is registered. */
export const MODELS_STABLE_ENTITY_ID = "models";

/** Workspace identity for DruChi Studio's entity-authoring form. Not a production Models record. */
export const STUDIO_ENTITY_AUTHORING_ID = "studio-entity-authoring";

const modelsFormPresentation: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: operation("hidden", "hidden"),
  edit: operation("compact", "collapsible")
};

export function formPresentationForEntity(entityId: string): EntityFormPresentationMetadata | null {
  if (entityId === MODELS_WORKSPACE_ENTITY_ID || entityId === MODELS_STABLE_ENTITY_ID || entityId === STUDIO_ENTITY_AUTHORING_ID) return modelsFormPresentation;
  return null;
}

function operation(informationBar: InformationBarChrome, mobileInformationBar: InformationBarChrome): OperationFormPresentation {
  return {
    mode: "workspace",
    target: "auto",
    reusePolicy: "reuse-workspace",
    chrome: {
      sidebar: "hidden",
      applicationHeader: "compact",
      informationBar,
      breadcrumb: "visible",
      workspaceTabs: "visible"
    },
    window: {
      state: "maximized",
      sizeProfile: "large",
      resizable: true,
      rememberState: false
    },
    mobile: {
      presentation: "full-screen",
      informationBar: mobileInformationBar,
      actions: "sticky-bottom"
    },
    platformOverrides: {
      mobile: {
        chrome: {
          breadcrumb: "hidden",
          workspaceTabs: "hidden"
        }
      }
    }
  };
}
