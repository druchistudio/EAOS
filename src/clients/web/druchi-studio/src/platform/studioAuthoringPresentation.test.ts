import { describe, expect, it } from "vitest";
import { validatePresentation } from "@eaos/entity-workspace";
import { STUDIO_AUTHORING_ENTITY_ID, studioAuthoringPresentationForEntity } from "./studioAuthoringPresentation";

describe("Studio-owned entity authoring presentation policy", () => {
  it("applies only to the Studio authoring entity and validates", () => {
    const policy = studioAuthoringPresentationForEntity(STUDIO_AUTHORING_ENTITY_ID);
    expect(policy).not.toBeNull();
    expect(validatePresentation(policy)).toEqual([]);
    expect(studioAuthoringPresentationForEntity("Models")).toBeNull();
    expect(studioAuthoringPresentationForEntity("Customer")).toBeNull();
  });
});
