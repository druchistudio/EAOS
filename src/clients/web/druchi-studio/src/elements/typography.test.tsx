import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import {
  Typography,
  TypographyProvider,
  TypographySettings,
  normalizeTypographySize,
  validateTypographyOverrides
} from "@eaos/ui";

describe("semantic typography", () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  it("clamps and rounds role sizes to the supported 0.6rem–3rem range", () => {
    expect(normalizeTypographySize(0.2)).toBe(0.6);
    expect(normalizeTypographySize(0.73)).toBe(0.725);
    expect(normalizeTypographySize(3.4)).toBe(3);
  });

  it("accepts only registered roles and valid rem values", () => {
    expect(validateTypographyOverrides({
      "page-title": 2.1,
      "body": 1.1,
      "unknown-role": 1.2,
      "form-label": 3.5
    })).toEqual({ "page-title": 2.1, "body": 1.1 });
  });

  it("renders text through a required semantic role", () => {
    render(<Typography variant="page-title" as="h1">Products</Typography>);
    const heading = screen.getByRole("heading", { name: "Products" });
    expect(heading.getAttribute("data-typography-role")).toBe("page-title");
    expect(heading.style.fontSize).toBe("1.75rem");
  });

  it("uses application defaults and prevents arbitrary font-size overrides", () => {
    render(
      <TypographyProvider applicationDefaults={{ "page-title": { defaultSizeRem: 2.25 } }}>
        <Typography variant="page-title" as="h1" style={{ fontSize: "9px" }}>Products</Typography>
      </TypographyProvider>
    );
    expect(screen.getByRole("heading", { name: "Products" }).style.fontSize).toBe("2.25rem");
  });

  it("resolves typography defaults in platform, application, then tenant order", () => {
    render(
      <TypographyProvider
        applicationDefaults={{ "page-title": { defaultSizeRem: 2 } }}
        tenantDefaults={{ "page-title": { defaultSizeRem: 2.25 } }}
      >
        <Typography variant="page-title" as="h1">Products</Typography>
      </TypographyProvider>
    );
    expect(screen.getByRole("heading", { name: "Products" }).style.fontSize).toBe("2.25rem");
  });

  it("saves role overrides locally and applies them to semantic text", async () => {
    render(
      <TypographyProvider storageKey="test.typography">
        <Typography variant="page-title" as="h1">Products</Typography>
        <TypographySettings roles={["page-title"]} />
      </TypographyProvider>
    );
    const slider = screen.getByRole("slider", { name: "page-title font size in rem" });
    fireEvent.change(slider, { target: { value: "2.25" } });
    await waitFor(() => expect(JSON.parse(localStorage.getItem("test.typography") ?? "{}")["page-title"]).toBe(2.25));
    await waitFor(() => expect(screen.getByRole("heading", { name: "Products" }).style.fontSize).toBe("2.25rem"));
  });
});
