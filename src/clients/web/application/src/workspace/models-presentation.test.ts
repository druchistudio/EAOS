import { describe, expect, it } from "vitest";
import { validatePresentation } from "@eaos/entity-workspace";
import { formPresentationForEntity, MODELS_STABLE_ENTITY_ID, MODELS_WORKSPACE_ENTITY_ID } from "./models-presentation";

describe("application-owned Models presentation policy", () => {
  it("applies only to the two supported Models aliases", () => {
    const policy = formPresentationForEntity(MODELS_WORKSPACE_ENTITY_ID);
    expect(policy).not.toBeNull();
    expect(formPresentationForEntity(MODELS_STABLE_ENTITY_ID)).toBe(policy);
    expect(formPresentationForEntity("Customer")).toBeNull();
    expect(formPresentationForEntity("studio-entity-authoring")).toBeNull();
    expect(validatePresentation(policy)).toEqual([]);
  });
});
