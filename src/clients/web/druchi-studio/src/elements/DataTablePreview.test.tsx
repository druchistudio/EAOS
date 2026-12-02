import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import DataTablePreview from "./DataTablePreview";

const themeKey = "eaos.studio.themeTokens.prototype.v1";

function rowNames(table: HTMLElement) {
  return [...table.querySelectorAll("tbody tr")].map((row) => row.textContent ?? "");
}

describe("DataTable preview", () => {
  it("keeps Admin client sorting and CMS server order independent", async () => {
    const user = userEvent.setup();
    localStorage.removeItem(themeKey);
    render(<DataTablePreview />);

    expect(screen.getByRole("heading", { name: "DataTable Preview" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Admin theme" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "CMS theme" })).toBeTruthy();
    expect(localStorage.getItem(themeKey)).toBeNull();

    const admin = document.querySelector<HTMLElement>('[data-theme="admin"]');
    const cms = document.querySelector<HTMLElement>('[data-theme="cms"]');
    expect(admin?.getAttribute("data-theme-status")).toBe("ready");
    expect(cms?.getAttribute("data-theme-status")).toBe("ready");
    expect(admin?.style.backgroundColor).not.toBe(cms?.style.backgroundColor);

    const client = screen.getByRole("table", { name: "Client rows" });
    const server = screen.getByRole("table", { name: "Server rows" });
    expect(client.querySelector("caption")?.textContent).toBe("Client rows");
    expect(server.querySelectorAll("th[scope='col']").length).toBeGreaterThan(0);
    expect(within(client).getByRole("checkbox", { name: "Select all rows on this page" })).toBeTruthy();
    expect(within(server).queryByRole("checkbox")).toBeNull();
    expect(rowNames(client)).toEqual(["Ada2", "Cleo3", "Beryl1"]);
    expect(rowNames(server)).toEqual(["Ada2", "Cleo3", "Beryl1"]);

    const clientScore = within(client).getByRole("button", { name: "Score" });
    clientScore.focus();
    await user.keyboard("{Enter}");
    expect(rowNames(client)).toEqual(["Beryl1", "Ada2", "Cleo3"]);
    expect(rowNames(server)).toEqual(["Ada2", "Cleo3", "Beryl1"]);

    await user.click(within(server).getByRole("button", { name: "Score" }));
    expect(rowNames(server)).toEqual(["Ada2", "Cleo3", "Beryl1"]);
    expect(rowNames(client)).toEqual(["Beryl1", "Ada2", "Cleo3"]);
    expect(localStorage.getItem(themeKey)).toBeNull();
  });
});
