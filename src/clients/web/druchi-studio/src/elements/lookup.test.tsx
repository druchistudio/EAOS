import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { Lookup } from "@eaos/ui";

const options = [
  { id: "p1", label: "Red saree" },
  { id: "p2", label: "Blue shirt" },
  { id: "p3", label: "Green scarf" }
];

function trigger() {
  return document.querySelector(".eaos-lookup-trigger") as HTMLButtonElement;
}

function openSearch(user: ReturnType<typeof userEvent.setup>) {
  return user.click(trigger()).then(async () => {
    const search = await screen.findByPlaceholderText("Search…");
    expect(search.getAttribute("cmdk-input")).not.toBeNull();
    return search as HTMLInputElement;
  });
}

describe("Lookup", () => {
  it("opens an integrated CommandInput inside the Combobox and filters options", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    const view = render(<Lookup aria-label="Product" value="" options={options} onValueChange={onValueChange} />);

    expect(trigger().className).toContain("border-solid");
    expect(document.querySelector("[data-lookup='true']")).toBeTruthy();
    expect(screen.queryByPlaceholderText("Search…")).toBeNull();

    const search = await openSearch(user);
    expect(document.activeElement).toBe(search);

    await user.type(search, "blue");
    expect(search.value).toBe("blue");
    expect(screen.getByRole("option", { name: "Blue shirt" })).toBeTruthy();
    expect(screen.queryByRole("option", { name: "Red saree" })).toBeNull();

    await user.clear(search);
    expect(screen.getByRole("option", { name: "Red saree" })).toBeTruthy();
    await user.click(screen.getByRole("option", { name: "Green scarf" }));
    expect(onValueChange).toHaveBeenCalledWith("p3");
    view.rerender(<Lookup aria-label="Product" value="p3" options={options} onValueChange={onValueChange} />);
    await waitFor(() => expect(screen.queryByPlaceholderText("Search…")).toBeNull());
    expect(trigger().textContent).toContain("Green scarf");
  });

  it("keeps the selected label after rerender and while filtered out of the list", async () => {
    const user = userEvent.setup();
    const { rerender } = render(<Lookup aria-label="Product" value="p1" options={options} onValueChange={() => undefined} />);
    expect(trigger().textContent).toContain("Red saree");

    rerender(<Lookup aria-label="Product" value="p1" options={[...options]} onValueChange={() => undefined} />);
    expect(trigger().textContent).toContain("Red saree");

    const search = await openSearch(user);
    await user.type(search, "blue");
    expect(screen.queryByRole("option", { name: "Red saree" })).toBeNull();
    expect(trigger().textContent).toContain("Red saree");
  });

  it("clears the selected entity id and supports disabled/readonly/invalid states", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    const { rerender } = render(
      <Lookup aria-label="Product" value="p2" options={options} onValueChange={onValueChange} clearable />
    );
    await openSearch(user);
    await user.click(await screen.findByRole("option", { name: "Clear selection" }));
    expect(onValueChange).toHaveBeenCalledWith("");

    rerender(<Lookup aria-label="Product" value="p2" options={options} disabled onValueChange={onValueChange} />);
    expect(trigger().disabled).toBe(true);

    rerender(<Lookup aria-label="Product" value="p2" options={options} readOnly onValueChange={onValueChange} />);
    expect(trigger().disabled).toBe(true);
    expect(trigger().getAttribute("data-readonly")).toBe("true");

    rerender(<Lookup aria-label="Product" value="" options={options} invalid onValueChange={onValueChange} />);
    expect(trigger().getAttribute("aria-invalid")).toBe("true");
  });

  it("notifies remote search and shows loading or empty copy without exposing a second SearchInput", async () => {
    const user = userEvent.setup();
    const onSearchChange = vi.fn();
    render(
      <Lookup
        aria-label="Product"
        value=""
        options={[]}
        remoteFilter
        pending
        onSearchChange={onSearchChange}
        onValueChange={() => undefined}
        chooseAction={<button type="button">Choose</button>}
      />
    );
    expect(screen.getByRole("button", { name: "Choose" })).toBeTruthy();
    expect(document.querySelectorAll("[data-lookup='true']").length).toBe(1);
    const search = await openSearch(user);
    await user.type(search, "sku");
    expect(onSearchChange).toHaveBeenLastCalledWith("sku");
    expect(screen.getByText("Loading…")).toBeTruthy();
  });

  it("supports standard Combobox keyboard open, option navigation, commit, and Escape close", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(
      <div>
        <button type="button">Before</button>
        <Lookup aria-label="Product" value="" options={options} onValueChange={onValueChange} />
        <button type="button">After</button>
      </div>
    );

    await user.tab();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Before" }));

    await user.tab();
    expect(document.activeElement).toBe(trigger());
    expect(trigger().className).toMatch(/focus(?:-visible)?:border/);

    await user.keyboard("{Enter}");
    const search = await screen.findByPlaceholderText("Search…");
    await waitFor(() => expect(document.activeElement).toBe(search));
    expect(document.querySelectorAll("input:not([type='hidden'])").length).toBe(1);

    await user.keyboard("{ArrowDown}{ArrowDown}{Enter}");
    await waitFor(() => expect(onValueChange).toHaveBeenCalled());
    expect(onValueChange.mock.calls.at(-1)?.[0]).toBeTruthy();
    await waitFor(() => expect(screen.queryByPlaceholderText("Search…")).toBeNull());
    expect(document.activeElement).toBe(trigger());

    await user.keyboard("{Enter}");
    await screen.findByPlaceholderText("Search…");
    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByPlaceholderText("Search…")).toBeNull());

    await user.tab({ shift: true });
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Before" }));
    await user.tab();
    expect(document.activeElement).toBe(trigger());
    await user.tab();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "After" }));
  });

  it("opens the popup with Space without a second external search field", async () => {
    const user = userEvent.setup();
    render(<Lookup aria-label="Product" value="" options={options} onValueChange={() => undefined} />);
    trigger().focus();
    await user.keyboard(" ");
    expect(await screen.findByPlaceholderText("Search…")).toBeTruthy();
    expect(document.querySelectorAll(".eaos-lookup input:not([type='hidden'])").length).toBe(0);
    expect(document.querySelectorAll("[cmdk-input]").length).toBe(1);
  });
});
