import { describe, expect, it } from "vitest";
import { BUTTON_COMPATIBILITY, BUTTON_TOKEN_REQUIREMENTS } from "@eaos/ui";

describe("Button compatibility metadata", () => {
  it("records the public Button contract as static data", () => {
    expect(BUTTON_COMPATIBILITY.id).toBe("Button");
    expect(BUTTON_COMPATIBILITY.package).toBe("@eaos/ui");
    expect(BUTTON_COMPATIBILITY.introducedVersion).toBe("0.1.0");
    expect(BUTTON_COMPATIBILITY.props).toEqual(["variant", "size", "className"]);
    expect(BUTTON_COMPATIBILITY.inheritedAttributes).toContain("HTML button");
    expect(BUTTON_COMPATIBILITY.defaults).toEqual({ variant: "default", size: "md", type: "button" });
    expect(BUTTON_COMPATIBILITY.minimumTokenContract).toBe("1");
    expect(BUTTON_COMPATIBILITY.contexts).toEqual(["admin", "cms"]);
    expect(BUTTON_COMPATIBILITY.requiredTokenKeys).toEqual(BUTTON_TOKEN_REQUIREMENTS.requiredKeys);
    expect(BUTTON_COMPATIBILITY.keyboard).toContain("Tab");
    expect(BUTTON_COMPATIBILITY.focus).toContain("focus");
    expect(BUTTON_COMPATIBILITY.deprecation).toBe("none");
    expect(BUTTON_COMPATIBILITY.breakingChange).toBe("none");
    expect(Object.values(BUTTON_COMPATIBILITY).every((value) => typeof value !== "function")).toBe(true);
  });
});