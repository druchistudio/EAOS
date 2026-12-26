import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import DruChiBlocksLibrary from "./DruChiBlocksLibrary";

describe("DruChi Blocks Library", () => {
  it("renders the industry-filtered Block catalogue and first-class content form", () => {
    render(<DruChiBlocksLibrary />);
    expect(screen.getByRole("heading", { name: "Blocks Library" })).toBeTruthy();
    expect(screen.getByRole("combobox", { name: "Filter by industry" })).toHaveProperty("value", "Manufacturing");
    expect(screen.getByRole("button", { name: /Hero – Manufacturing/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: /Capabilities Grid/ })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Heading required" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Supporting text" })).toBeTruthy();
    expect(screen.getByText(/Edit only the content values/)).toBeTruthy();
  });

  it("opens the governed Block catalogue from Create Block", () => {
    const onManageCatalogue = vi.fn();
    render(<DruChiBlocksLibrary onManageCatalogue={onManageCatalogue} />);
    fireEvent.click(screen.getByRole("button", { name: /Create Block/ }));
    expect(onManageCatalogue).toHaveBeenCalledOnce();
  });

  it("switches between Block Preview and Full Page Preview", () => {
    render(<DruChiBlocksLibrary />);
    expect(screen.queryByText("PRECISION INDUSTRIES")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Full Page Preview" }));
    expect(screen.getByText("PRECISION INDUSTRIES")).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Capabilities built around your needs" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Block Preview" }));
    expect(screen.queryByText("PRECISION INDUSTRIES")).toBeNull();
  });

  it("filters Block variants by industry", () => {
    render(<DruChiBlocksLibrary />);
    const industry = screen.getByRole("combobox", { name: "Filter by industry" });
    fireEvent.change(industry, { target: { value: "Retail / Grocery" } });
    expect(screen.getByRole("button", { name: /Hero – Retail Store/ })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Hero – Manufacturing/ })).toBeNull();
  });

  it("covers all eight governed industry profiles with distinct Block samples", () => {
    render(<DruChiBlocksLibrary />);
    const industry = screen.getByRole("combobox", { name: "Filter by industry" });
    const profiles = ["Retail / Grocery", "Education", "Hospitality", "Distributor / Stockist", "Manufacturing", "Corporate / Professional", "SaaS / Technology", "Non-profit / Community"];
    for (const profile of profiles) {
      fireEvent.change(industry, { target: { value: profile } });
      const cards = screen.getAllByRole("button").filter(button => button.className.includes("db-block-card"));
      expect(cards.length).toBeGreaterThanOrEqual(2);
    }
  });

  it("renders content controls from the selected Block schema and keeps structure metadata read-only", () => {
    render(<DruChiBlocksLibrary />);
    expect(screen.getByRole("textbox", { name: "Heading required" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Supporting text" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Primary action label required" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Primary action link required" })).toHaveProperty("type", "url");
    fireEvent.click(screen.getByRole("tab", { name: "details" }));
    expect(screen.getByText("manufacturing", { exact: true })).toBeTruthy();
    expect(screen.getByText("illustrative-unregistered", { exact: true })).toBeTruthy();
    expect(screen.getByText("not-connected", { exact: true })).toBeTruthy();
  });

  it("supports device viewport controls", () => {
    render(<DruChiBlocksLibrary />);
    const mobile = screen.getByRole("button", { name: "mobile preview" });
    fireEvent.click(mobile);
    expect(mobile.getAttribute("aria-pressed")).toBe("true");
    fireEvent.click(screen.getByRole("button", { name: "tablet preview" }));
    expect(screen.getByRole("button", { name: "tablet preview" }).getAttribute("aria-pressed")).toBe("true");
  });

  it("supports zoom controls and reset", () => {
    const { container } = render(<DruChiBlocksLibrary />);
    const zoomValue = () => container.querySelector(".db-zoom-controls span")?.textContent;
    fireEvent.click(screen.getByRole("button", { name: "Zoom in" }));
    expect(zoomValue()).toBe("110%");
    fireEvent.click(screen.getByRole("button", { name: "Zoom out" }));
    expect(zoomValue()).toBe("100%");
    fireEvent.click(screen.getByRole("button", { name: "Zoom in" }));
    fireEvent.click(screen.getByRole("button", { name: "Reset zoom" }));
    expect(zoomValue()).toBe("100%");
  });

  it("expands only the right-side preview panel while preserving the Blocks workspace shell", () => {
    const { container } = render(<DruChiBlocksLibrary />);
    fireEvent.click(screen.getByRole("button", { name: "Full Page Preview" }));
    fireEvent.click(screen.getByRole("button", { name: "Workspace Preview" }));
    expect(screen.getByRole("button", { name: "Exit Workspace Preview" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Capabilities built around your needs" })).toBeTruthy();
    expect(screen.getByRole("link", { name: "EAOS Studio home" })).toBeTruthy();
    expect(screen.getByRole("link", { name: /Blocks/ })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Blocks Library" })).toBeTruthy();
    expect(screen.getByRole("region", { name: "Block catalogue" })).toBeTruthy(); // CSS hides the catalogue visually; it remains mounted for a reversible workspace toggle.
    expect(container.querySelector(".db-content")?.classList.contains("workspace-preview")).toBe(true);
    fireEvent.click(screen.getByRole("button", { name: "Exit Workspace Preview" }));
    expect(container.querySelector(".db-content")?.classList.contains("workspace-preview")).toBe(false);
    expect(screen.getByRole("button", { name: "Full Page Preview" }).getAttribute("class")).toContain("active");
  });

  it("updates the local preview using EAOS first-class form controls without claiming publication", () => {
    render(<DruChiBlocksLibrary />);
    const heading = screen.getByRole("textbox", { name: "Heading required" });
    fireEvent.change(heading, { target: { value: "Precision Components for Tomorrow" } });
    fireEvent.click(screen.getByRole("button", { name: "Save Changes" }));
    expect(screen.getByRole("heading", { name: "Precision Components for Tomorrow" })).toBeTruthy();
    expect(screen.getByRole("status").textContent).toContain("updated locally");
    expect(screen.getByRole("status").textContent).toContain("not published");
  });
});
