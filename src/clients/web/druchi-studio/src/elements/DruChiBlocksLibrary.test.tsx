import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import DruChiBlocksLibrary from "./DruChiBlocksLibrary";

describe("DruChi Blocks Library", () => {
  it("renders the industry-filtered Block catalogue and first-class content form", () => {
    render(<DruChiBlocksLibrary />);
    expect(screen.getByRole("heading", { name: "Blocks Library" })).toBeTruthy();
    expect(screen.getByRole("combobox", { name: "Filter by industry" })).toHaveProperty("value", "Manufacturing");
    expect(screen.getByRole("button", { name: /Hero – Manufacturing/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: /Capabilities Grid/ })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Heading required" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Sub Heading" })).toBeTruthy();
    expect(screen.getByText(/Edit only the content values/)).toBeTruthy();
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

  it("supports device viewport controls", () => {
    render(<DruChiBlocksLibrary />);
    const mobile = screen.getByRole("button", { name: "mobile preview" });
    fireEvent.click(mobile);
    expect(mobile.getAttribute("aria-pressed")).toBe("true");
    fireEvent.click(screen.getByRole("button", { name: "tablet preview" }));
    expect(screen.getByRole("button", { name: "tablet preview" }).getAttribute("aria-pressed")).toBe("true");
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
