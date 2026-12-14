import { describe, expect, it } from "vitest";
import { blankField, clearIncompatibleProperties, cloneField, entityDescriptionIssue, entityNameIssue, fieldMetadataProfile, incompatibleFieldProperties, numericCustomizationFromSaved, numericScaleConstraint, validateField, withNumericDefaults } from "./entityFieldState";

describe("entity field state", () => {
  it("clones a field with a new identity and leaves the original unchanged", () => {
    const original = { ...blankField(), fieldId: "price", declarationId: "product-price", displayLabel: "Price", financial: true, dataType: "Decimal" };
    const cloned = cloneField(original, [original]);
    expect(cloned.fieldId).toBe("price-copy");
    expect(cloned.declarationId).toBe("product-price-copy");
    expect(cloned.displayLabel).toBe("Price");
    expect(original.fieldId).toBe("price");
    expect(validateField(cloned, [original])).toEqual([]);
  });

  it("rejects a duplicate field name and keeps decimal-only values until they are cleared", () => {
    const price = { ...blankField(), fieldId: "price", declarationId: "product-price", displayLabel: "Price", dataType: "Decimal", financial: true, precision: "38" };
    const duplicate = { ...price };
    expect(validateField(duplicate, [price]).some(issue => issue.includes("unique"))).toBe(true);
    const changed = { ...price, dataType: "Text" };
    expect(incompatibleFieldProperties(changed).length).toBeGreaterThan(0);
    const cleared = clearIncompatibleProperties(changed);
    expect(cleared.financial).toBe(false);
    expect(cleared.precision).toBe("");
    expect(incompatibleFieldProperties(cleared)).toEqual([]);
  });

  it("copies decimal metadata onto a clone and keeps the source identity", () => {
    const original = { ...blankField(), fieldId: "price", declarationId: "product-price", displayLabel: "Price", dataType: "Decimal", financial: true, precision: "18", scale: "2", roundingPolicy: "ToEven" };
    const cloned = cloneField(original, [original]);
    expect(cloned.precision).toBe("18");
    expect(cloned.scale).toBe("2");
    expect(cloned.roundingPolicy).toBe("ToEven");
    expect(cloned.financial).toBe(true);
    expect(cloned.fieldId).not.toBe(original.fieldId);
    expect(cloned.declarationId).not.toBe(original.declarationId);
  });

  it("exposes decimal settings only for decimal fields", () => {
    expect(fieldMetadataProfile("Decimal")).toMatchObject({ numeric: true, financial: true });
    for (const dataType of ["Text", "Integer", "Boolean", "Date", "DateTime", "Identifier"])
      expect(fieldMetadataProfile(dataType)).toMatchObject({ numeric: false, financial: false });
    expect(fieldMetadataProfile("Boolean").defaultGuidance).toContain("true or false");
    expect(fieldMetadataProfile("Date").defaultGuidance).toContain("YYYY-MM-DD");
  });

  it("uses the Decimal maximum precision and scale 6 until the user customizes them", () => {
    const created = withNumericDefaults({ ...blankField(), dataType: "Decimal" }, { precision: false, scale: false });
    expect(created.precision).toBe("38");
    expect(created.scale).toBe("6");

    const customizedPrecision = withNumericDefaults(
      { ...created, precision: "18" },
      { precision: true, scale: false }
    );
    expect(customizedPrecision.precision).toBe("18");
    expect(customizedPrecision.scale).toBe("6");

    const limited = withNumericDefaults(
      { ...blankField(), dataType: "Decimal", precision: "4" },
      { precision: true, scale: false }
    );
    expect(limited.scale).toBe("4");
    expect(numericScaleConstraint(limited, { precision: true, scale: false })).toContain("reduced to 4");

    const saved = { ...blankField(), dataType: "Decimal", precision: "18", scale: "2", roundingPolicy: "ToEven" };
    const editing = withNumericDefaults(saved, numericCustomizationFromSaved(saved));
    expect(editing.precision).toBe("18");
    expect(editing.scale).toBe("2");
    expect(withNumericDefaults({ ...saved, dataType: "Text" }, numericCustomizationFromSaved(saved)).precision).toBe("18");
  });

  it("rejects a decimal scale that exceeds precision", () => {
    const field = { ...blankField(), fieldId: "price", declarationId: "product-price", displayLabel: "Price", dataType: "Decimal", precision: "4", scale: "6" };
    expect(validateField(field, [])).toContain("Decimal scale must not exceed precision.");
    expect(validateField({ ...field, scale: "4" }, [])).toEqual([]);
  });

  it("requires an entity name and keeps description optional", () => {
    expect(entityNameIssue("  ")).toContain("Entity name is required");
    expect(entityNameIssue(" Product ")).toBeNull();
    expect(entityNameIssue("a".repeat(201))).toContain("200");
    expect(entityDescriptionIssue("")).toBeNull();
    expect(entityDescriptionIssue(" Product master data ")).toBeNull();
    expect(entityDescriptionIssue("a".repeat(1001))).toContain("1000");
  });
});