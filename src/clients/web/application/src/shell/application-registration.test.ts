import { describe, expect, it } from "vitest";
import { applicationRegistrationByCode } from "./application-registration";

describe("application-owned shell registrations", () => {
  it("preserves first-party application shell defaults", () => {
    expect(applicationRegistrationByCode("commerce")).toMatchObject({
      identity: { code: "commerce", displayName: "DruChi Commerce" },
      navigationPresentation: "tree",
      panel: false
    });
    expect(applicationRegistrationByCode("academy")).toMatchObject({
      identity: { code: "academy", displayName: "DruChi Academy" },
      navigationPresentation: "tree",
      panel: false
    });
    expect(applicationRegistrationByCode("smp")).toMatchObject({
      identity: { code: "smp", displayName: "EAOS SMP" },
      navigationPresentation: "accordion",
      panel: true
    });
    expect(applicationRegistrationByCode("studio")).toMatchObject({
      identity: { code: "studio", displayName: "DruChi Studio" },
      navigationPresentation: "accordion",
      panel: true
    });
  });

  it("provides neutral defaults for an application not in the first-party composition", () => {
    expect(applicationRegistrationByCode("inventory-pro")).toEqual({
      identity: { code: "inventory-pro", displayName: "inventory-pro" },
      navigationPresentation: "tree",
      navigation: [],
      routes: []
    });
  });
});
