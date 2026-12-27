import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import WebStudioWorkspace from "./WebStudioWorkspace";

vi.mock("./DruChiElementsLibrary", () => ({
  default: ({ initialArea }: { initialArea: string }) => <div data-testid="elements-library">{initialArea}</div>
}));

vi.mock("./DruChiBlocksLibrary", () => ({
  default: () => <div data-testid="blocks-library">Blocks visual library</div>
}));

vi.mock("../admin-experience/AdminExperienceScreens", () => ({
  AdminExperienceScreen: ({ section }: { section: string }) => <div data-testid="catalogue-screen">{section}</div>
}));

describe("Web Studio visual library navigation", () => {
  it("shows Blocks, Sections, Page Templates and Website Templates under Visual Libraries", () => {
    render(<WebStudioWorkspace />);
    expect(screen.getByRole("heading", { name: "VISUAL LIBRARIES" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Blocks" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Sections" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Page Templates" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Website Templates" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Guidelines" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "API Reference" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Blocks Preview" })).toBeNull();
  });

  it("opens the existing Section, Page Template and Website Template visual-library screens", () => {
    render(<WebStudioWorkspace />);
    fireEvent.click(screen.getByRole("button", { name: "Sections" }));
    expect(screen.getByTestId("catalogue-screen").textContent).toBe("Section Catalogue");
    fireEvent.click(screen.getByRole("button", { name: "Page Templates" }));
    expect(screen.getByTestId("catalogue-screen").textContent).toBe("Page Template Catalogue");
    fireEvent.click(screen.getByRole("button", { name: "Website Templates" }));
    expect(screen.getByTestId("catalogue-screen").textContent).toBe("Website Template Catalogue");
  });

  it("opens the existing Blocks Library from the renamed Blocks navigation item", () => {
    render(<WebStudioWorkspace />);
    fireEvent.click(screen.getByRole("button", { name: "Blocks" }));
    expect(screen.getByTestId("blocks-library").textContent).toBe("Blocks visual library");
  });
});
