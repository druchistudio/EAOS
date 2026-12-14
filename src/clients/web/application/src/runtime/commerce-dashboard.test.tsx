import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { RuntimeDashboard } from "../engines/api";
import { CommerceDashboard } from "./CommerceDashboard";

const dashboard: RuntimeDashboard = {
  applicationCode: "commerce",
  planName: "Starter",
  valuationMethod: "FIFO",
  productCount: 2,
  lowStockCount: 1,
  stockValue: "40.00",
  purchaseCount: 1,
  purchaseAmount: "25.00",
  salesCount: 1,
  salesAmount: "10.00",
  recent: [{ source: "Purchase", title: "Receipt 1", detail: "25.00" }]
};

describe("commerce dashboard", () => {
  it("shows persisted totals and an empty activity state", () => {
    const { rerender } = render(<CommerceDashboard status="loading" dashboard={null} />);
    expect(screen.getByRole("status").textContent).toContain("Loading");
    rerender(<CommerceDashboard status="ready" dashboard={dashboard} />);
    expect(screen.getByRole("heading", { name: "DruChi Commerce" })).toBeTruthy();
    expect(screen.getByText("Starter. Inventory valuation is FIFO. Figures come from this application instance.")).toBeTruthy();
    expect(screen.getByText("40.00")).toBeTruthy();
    expect(screen.getByText("Purchase: Receipt 1 · 25.00")).toBeTruthy();
    rerender(<CommerceDashboard status="ready" dashboard={{ ...dashboard, recent: [] }} />);
    expect(screen.getByText("No purchases, sales, or stock movements have been posted.")).toBeTruthy();
  });
});
