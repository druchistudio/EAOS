import React from "react";
import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import {
  Accordion, AccordionContent, AccordionItem, AccordionTrigger,
  AlertDialog, Dialog, DropdownMenu, DropdownMenuItem,
  Tabs, TabsContent, TabsList, TabsTrigger, Tooltip
} from "@eaos/ui";

describe("EAOS UI interaction primitives", () => {
  it("opens and closes a controlled native dialog and reports Escape", async () => {
    const onOpenChange = vi.fn();
    const { rerender } = render(<Dialog open onOpenChange={onOpenChange} titleId="dialog-title">
      <h2 id="dialog-title">Preferences</h2>
    </Dialog>);
    const dialog = screen.getByRole("dialog", { name: "Preferences" }) as HTMLDialogElement;
    await waitFor(() => expect(dialog.open).toBe(true));
    fireEvent(dialog, new Event("cancel", { bubbles: false, cancelable: true }));
    expect(onOpenChange).toHaveBeenCalledWith(false);
    rerender(<Dialog open={false} onOpenChange={onOpenChange}>Closed</Dialog>);
    await waitFor(() => expect(dialog.open).toBe(false));
  });

  it("renders alert dialog actions and exposes alertdialog semantics", () => {
    const onConfirm = vi.fn();
    render(<AlertDialog open onOpenChange={vi.fn()} title="Delete item" description="This cannot be undone." onConfirm={onConfirm} />);
    expect(screen.getByRole("alertdialog", { name: "Delete item" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it("provides tooltip text to the accessibility tree", () => {
    render(<Tooltip content="Helpful detail"><button>Help</button></Tooltip>);
    expect(screen.getByRole("tooltip").textContent).toBe("Helpful detail");
    expect(screen.getByRole("button", { name: "Help" }).getAttribute("aria-describedby")).toBeTruthy();
  });

  it("supports dropdown keyboard navigation and Escape focus restoration", async () => {
    render(<DropdownMenu trigger="Actions">
      <DropdownMenuItem>Rename</DropdownMenuItem><DropdownMenuItem>Archive</DropdownMenuItem>
    </DropdownMenu>);
    const trigger = screen.getByText("Actions");
    fireEvent.click(trigger);
    const rename = await screen.findByRole("menuitem", { name: "Rename" });
    await waitFor(() => expect(document.activeElement).toBe(rename));
    fireEvent.keyDown(document, { key: "ArrowDown" });
    expect(document.activeElement).toBe(screen.getByRole("menuitem", { name: "Archive" }));
    fireEvent.keyDown(document, { key: "Escape" });
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("uses instance-scoped tab and panel identifiers and supports arrow navigation", () => {
    render(<>
      <Tabs value="one" onValueChange={vi.fn()}><TabsList><TabsTrigger value="one">One</TabsTrigger><TabsTrigger value="two">Two</TabsTrigger></TabsList><TabsContent value="one">First</TabsContent><TabsContent value="two">Second</TabsContent></Tabs>
      <Tabs value="one" onValueChange={vi.fn()}><TabsList><TabsTrigger value="one">Other One</TabsTrigger></TabsList><TabsContent value="one">Other panel</TabsContent></Tabs>
    </>);
    const tab = screen.getByRole("tab", { name: "One" });
    const otherTab = screen.getByRole("tab", { name: "Other One" });
    expect(tab.id).not.toBe(otherTab.id);
    expect(tab.getAttribute("aria-controls")).not.toBe(otherTab.getAttribute("aria-controls"));
    tab.focus();
    fireEvent.keyDown(tab, { key: "ArrowRight" });
    expect(document.activeElement).toBe(screen.getByRole("tab", { name: "Two" }));
  });

  it("keeps a controlled dialog open when the owner ignores the close request", async () => {
    render(<Dialog open onOpenChange={() => undefined} titleId="locked-title">
      <h2 id="locked-title">Locked</h2>
    </Dialog>);
    const dialog = screen.getByRole("dialog", { name: "Locked" }) as HTMLDialogElement;
    await waitFor(() => expect(dialog.open).toBe(true));
    fireEvent(dialog, new Event("cancel", { bubbles: false, cancelable: true }));
    expect(dialog.open).toBe(true);
  });

  it("exposes accordion semantics when the trigger is wrapped", () => {
    render(<Accordion type="single" collapsible>
      <AccordionItem value="wrapped">
        <h3><AccordionTrigger>Wrapped</AccordionTrigger></h3>
        <AccordionContent>Wrapped panel</AccordionContent>
      </AccordionItem>
    </Accordion>);
    const trigger = screen.getByRole("button", { name: "Wrapped" });
    expect(trigger.getAttribute("aria-expanded")).toBe("false");
    expect(trigger.getAttribute("aria-controls")).toBeTruthy();
    fireEvent.click(trigger);
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByRole("region", { name: "Wrapped" }).hasAttribute("hidden")).toBe(false);
  });

  it("supports controlled accordion expansion and accessible trigger relationships", () => {
    const onValueChange = vi.fn();
    render(<Accordion type="single" value="" onValueChange={onValueChange}>
      <AccordionItem value="details"><AccordionTrigger>Details</AccordionTrigger><AccordionContent>More information</AccordionContent></AccordionItem>
    </Accordion>);
    const trigger = screen.getByRole("button", { name: "Details" });
    expect(trigger.getAttribute("aria-expanded")).toBe("false");
    expect(trigger.getAttribute("aria-controls")).toBeTruthy();
    fireEvent.click(trigger);
    expect(onValueChange).toHaveBeenCalledWith("details");
  });

  it("routes AlertDialog cancellation through the cancel action exactly once", () => {
    const onOpenChange = vi.fn();
    const onCancelAction = vi.fn();
    render(<AlertDialog open onOpenChange={onOpenChange} onCancelAction={onCancelAction} title="Discard changes" onConfirm={vi.fn()} />);
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(onCancelAction).toHaveBeenCalledTimes(1);
    expect(onOpenChange).toHaveBeenCalledWith(false);
  });

  it("closes dropdown after item activation", async () => {
    const onSelect = vi.fn();
    render(<DropdownMenu trigger="More actions">
      <DropdownMenuItem onClick={onSelect}>Rename</DropdownMenuItem>
    </DropdownMenu>);
    fireEvent.click(screen.getByText("More actions"));
    fireEvent.click(screen.getByRole("menuitem", { name: "Rename" }));
    expect(onSelect).toHaveBeenCalledTimes(1);
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  });

  it("dismisses dropdown on an outside pointer event", async () => {
    render(<><DropdownMenu trigger="Options"><DropdownMenuItem>Copy</DropdownMenuItem></DropdownMenu><button>Outside</button></>);
    fireEvent.click(screen.getByText("Options"));
    expect(screen.getByRole("menu")).toBeTruthy();
    fireEvent.pointerDown(screen.getByRole("button", { name: "Outside" }));
    await waitFor(() => expect(screen.queryByRole("menu")).toBeNull());
  });

  it("supports vertical tab navigation and Home/End boundaries", () => {
    render(<Tabs orientation="vertical" value="first" onValueChange={vi.fn()}>
      <TabsList>
        <TabsTrigger value="first">First</TabsTrigger>
        <TabsTrigger value="second">Second</TabsTrigger>
        <TabsTrigger value="third">Third</TabsTrigger>
      </TabsList>
      <TabsContent value="first">First panel</TabsContent>
      <TabsContent value="second">Second panel</TabsContent>
      <TabsContent value="third">Third panel</TabsContent>
    </Tabs>);
    const first = screen.getByRole("tab", { name: "First" });
    const second = screen.getByRole("tab", { name: "Second" });
    const third = screen.getByRole("tab", { name: "Third" });
    first.focus();
    fireEvent.keyDown(first, { key: "ArrowDown" });
    expect(document.activeElement).toBe(second);
    fireEvent.keyDown(second, { key: "End" });
    expect(document.activeElement).toBe(third);
    fireEvent.keyDown(third, { key: "Home" });
    expect(document.activeElement).toBe(first);
  });

  it("supports multiple accordion items and closes an expanded item", () => {
    render(<Accordion type="multiple" defaultValue={["one"]}>
      <AccordionItem value="one"><AccordionTrigger>One</AccordionTrigger><AccordionContent>One content</AccordionContent></AccordionItem>
      <AccordionItem value="two"><AccordionTrigger>Two</AccordionTrigger><AccordionContent>Two content</AccordionContent></AccordionItem>
    </Accordion>);
    const one = screen.getByRole("button", { name: "One" });
    const two = screen.getByRole("button", { name: "Two" });
    expect(one.getAttribute("aria-expanded")).toBe("true");
    expect(two.getAttribute("aria-expanded")).toBe("false");
    fireEvent.click(two);
    expect(two.getAttribute("aria-expanded")).toBe("true");
    fireEvent.click(one);
    expect(one.getAttribute("aria-expanded")).toBe("false");
  });

});
