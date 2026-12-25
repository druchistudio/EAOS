import React, { useMemo, useState } from "react";
import ReactDOM from "react-dom/client";
import {
  Accordion, AccordionContent, AccordionItem, AccordionTrigger,
  AlertDialog, Dialog, DropdownMenu, DropdownMenuItem,
  Tabs, TabsContent, TabsList, TabsTrigger, ThemeProvider, Tooltip
} from "@eaos/ui";
import "./harness.css";

const darkDefaults = {
  "color.background": { kind: "color" as const, value: "#0f1724" },
  "color.foreground": { kind: "color" as const, value: "#f8fafc" },
  "color.surface": { kind: "color" as const, value: "#1e293b" },
  "color.primary": { kind: "color" as const, value: "#93c5fd" },
  "color.accent": { kind: "color" as const, value: "#1e293b" },
  "color.danger": { kind: "color" as const, value: "#fca5a5" }
};

function Harness() {
  const theme = new URLSearchParams(window.location.search).get("theme") === "dark" ? "dark" : "light";
  const [dialogOpen, setDialogOpen] = useState(false);
  const [lockedDialogOpen, setLockedDialogOpen] = useState(false);
  const [overflowDialogOpen, setOverflowDialogOpen] = useState(false);
  const [alertOpen, setAlertOpen] = useState(false);
  const [alertConfirmCount, setAlertConfirmCount] = useState(0);
  const [alertCancelCount, setAlertCancelCount] = useState(0);
  const [alertOpenChangeCount, setAlertOpenChangeCount] = useState(0);
  const [horizontalTab, setHorizontalTab] = useState("account");
  const [verticalTab, setVerticalTab] = useState("one");
  const [secondTab, setSecondTab] = useState("alpha");
  const [controlledAccordion, setControlledAccordion] = useState("");
  const [dropdownSelection, setDropdownSelection] = useState("none");
  const productDefaults = useMemo(() => theme === "dark" ? darkDefaults : undefined, [theme]);

  return (
    <ThemeProvider context="admin" mode="applied" productDefaults={productDefaults}>
      <main className="harness" data-theme-name={theme}>
        <h1>EAOS UI primitives browser harness</h1>

        <section aria-labelledby="dialog-heading">
          <h2 id="dialog-heading">Dialog</h2>
          <div className="row">
            <button className="plain" type="button" onClick={() => setDialogOpen(true)}>Open preferences</button>
            <button className="plain" type="button" onClick={() => setLockedDialogOpen(true)}>Open locked dialog</button>
            <button className="plain" type="button" onClick={() => setOverflowDialogOpen(true)}>Open overflow dialog</button>
            <button className="plain" type="button">After dialog trigger</button>
          </div>
          <Dialog open={dialogOpen} onOpenChange={setDialogOpen} titleId="preferences-title" descriptionId="preferences-description">
            <header className="eaos-dialog__header">
              <h2 id="preferences-title">Preferences</h2>
              <p id="preferences-description">Update workspace display options.</p>
            </header>
            <div className="stack">
              <label>Display name <input aria-label="Display name" defaultValue="Ada" /></label>
              <label>Locale <input aria-label="Locale" defaultValue="en-GB" /></label>
              <button className="plain" type="button" onClick={() => setDialogOpen(false)}>Save preferences</button>
            </div>
          </Dialog>
          <Dialog
            open={lockedDialogOpen}
            onOpenChange={(next) => { if (next) setLockedDialogOpen(true); }}
            titleId="locked-title"
            descriptionId="locked-description"
          >
            <h2 id="locked-title">Locked dialog</h2>
            <p id="locked-description">Closing is ignored until the owner allows it.</p>
            <button className="plain" type="button">Keep working</button>
          </Dialog>
          <Dialog open={overflowDialogOpen} onOpenChange={setOverflowDialogOpen} titleId="overflow-title">
            <h2 id="overflow-title">Long dialog</h2>
            <div className="long-copy">
              {Array.from({ length: 24 }, (_, index) => <p key={index}>Overflow paragraph {index + 1}. This content is intentionally long so dialog sizing and scrolling can be inspected.</p>)}
              <button className="plain" type="button" onClick={() => setOverflowDialogOpen(false)}>Close long dialog</button>
            </div>
          </Dialog>
        </section>

        <section aria-labelledby="alert-heading">
          <h2 id="alert-heading">Alert dialog</h2>
          <div className="row">
            <button className="plain" type="button" onClick={() => setAlertOpen(true)}>Delete record</button>
            <span data-testid="alert-confirm-count">confirm:{alertConfirmCount}</span>
            <span data-testid="alert-cancel-count">cancel:{alertCancelCount}</span>
            <span data-testid="alert-openchange-count">openchange:{alertOpenChangeCount}</span>
          </div>
          <AlertDialog
            open={alertOpen}
            onOpenChange={(next) => { setAlertOpenChangeCount((count) => count + 1); setAlertOpen(next); }}
            title="Delete record"
            description="This action cannot be undone."
            confirmLabel="Delete"
            cancelLabel="Keep record"
            destructive
            onConfirm={() => { setAlertConfirmCount((count) => count + 1); setAlertOpen(false); }}
            onCancelAction={() => setAlertCancelCount((count) => count + 1)}
          />
        </section>

        <section aria-labelledby="tooltip-heading">
          <h2 id="tooltip-heading">Tooltip</h2>
          <div className="row">
            <button className="plain" type="button">Before tooltip</button>
            <Tooltip content="Saves the current draft">
              <button className="plain" type="button">Save draft</button>
            </Tooltip>
            <Tooltip content="Plain language explanation">
              <span tabIndex={0}>Focusable help</span>
            </Tooltip>
            <button className="plain" type="button">After tooltip</button>
          </div>
          <div className="clip-box">
            <Tooltip content="Clipped tooltip content that is wider than the overflow container">
              <button className="plain" type="button">Clipped help</button>
            </Tooltip>
          </div>
        </section>

        <section aria-labelledby="dropdown-heading">
          <h2 id="dropdown-heading">Dropdown menu</h2>
          <div className="row">
            <DropdownMenu trigger="Actions">
              <DropdownMenuItem onClick={() => setDropdownSelection("rename")}>Rename</DropdownMenuItem>
              <DropdownMenuItem disabled>Archive</DropdownMenuItem>
              <DropdownMenuItem destructive onClick={() => setDropdownSelection("delete")}>Delete</DropdownMenuItem>
            </DropdownMenu>
            <DropdownMenu trigger="More" align="end">
              <DropdownMenuItem onClick={() => setDropdownSelection("copy")}>Copy</DropdownMenuItem>
              <DropdownMenuItem onClick={() => setDropdownSelection("paste")}>Paste</DropdownMenuItem>
            </DropdownMenu>
            <button className="plain" type="button">Outside target</button>
            <span data-testid="dropdown-selection">selected:{dropdownSelection}</span>
          </div>
          <div className="edge-bottom">
            <DropdownMenu trigger="Edge menu">
              <DropdownMenuItem>First edge item</DropdownMenuItem>
              <DropdownMenuItem>Second edge item</DropdownMenuItem>
            </DropdownMenu>
          </div>
        </section>

        <section aria-labelledby="tabs-heading">
          <h2 id="tabs-heading">Tabs</h2>
          <Tabs value={horizontalTab} onValueChange={setHorizontalTab}>
            <TabsList aria-label="Workspace">
              <TabsTrigger value="account">Account</TabsTrigger>
              <TabsTrigger value="security">Security</TabsTrigger>
              <TabsTrigger value="billing" disabled>Billing</TabsTrigger>
              <TabsTrigger value="notifications">Notifications</TabsTrigger>
            </TabsList>
            <TabsContent value="account">Account panel</TabsContent>
            <TabsContent value="security">Security panel</TabsContent>
            <TabsContent value="billing">Billing panel</TabsContent>
            <TabsContent value="notifications">Notifications panel</TabsContent>
          </Tabs>
          <Tabs orientation="vertical" value={verticalTab} onValueChange={setVerticalTab}>
            <TabsList aria-label="Vertical workspace">
              <TabsTrigger value="one">One</TabsTrigger>
              <TabsTrigger value="two">Two</TabsTrigger>
              <TabsTrigger value="three">Three</TabsTrigger>
            </TabsList>
            <TabsContent value="one">First vertical panel</TabsContent>
            <TabsContent value="two">Second vertical panel</TabsContent>
            <TabsContent value="three">Third vertical panel</TabsContent>
          </Tabs>
          <Tabs value={secondTab} onValueChange={setSecondTab}>
            <TabsList aria-label="Secondary">
              <TabsTrigger value="alpha">Alpha</TabsTrigger>
              <TabsTrigger value="beta">Beta</TabsTrigger>
            </TabsList>
            <TabsContent value="alpha">Alpha panel</TabsContent>
            <TabsContent value="beta">Beta panel</TabsContent>
          </Tabs>
        </section>

        <section aria-labelledby="accordion-heading">
          <h2 id="accordion-heading">Accordion</h2>
          <Accordion type="single" defaultValue="details">
            <AccordionItem value="details">
              <AccordionTrigger>Details</AccordionTrigger>
              <AccordionContent>More information about this record.</AccordionContent>
            </AccordionItem>
            <AccordionItem value="history">
              <AccordionTrigger>History</AccordionTrigger>
              <AccordionContent>Recent changes appear here.</AccordionContent>
            </AccordionItem>
          </Accordion>
          <Accordion type="multiple" defaultValue={["one"]}>
            <AccordionItem value="one">
              <AccordionTrigger>Multiple one</AccordionTrigger>
              <AccordionContent>First multiple panel</AccordionContent>
            </AccordionItem>
            <AccordionItem value="two">
              <AccordionTrigger>Multiple two</AccordionTrigger>
              <AccordionContent>Second multiple panel</AccordionContent>
            </AccordionItem>
          </Accordion>
          <Accordion type="single" collapsible value={controlledAccordion} onValueChange={(value) => setControlledAccordion(String(value))}>
            <AccordionItem value="controlled">
              <AccordionTrigger>Controlled item</AccordionTrigger>
              <AccordionContent>Controlled accordion content</AccordionContent>
            </AccordionItem>
          </Accordion>
          <Accordion type="single" collapsible>
            <AccordionItem value="wrapped">
              <h3><AccordionTrigger>Wrapped trigger</AccordionTrigger></h3>
              <AccordionContent>Wrapped composition content</AccordionContent>
            </AccordionItem>
            <AccordionItem value="nested">
              <AccordionTrigger>Nested parent</AccordionTrigger>
              <AccordionContent>
                <Accordion type="single" collapsible>
                  <AccordionItem value="child">
                    <AccordionTrigger>Nested child</AccordionTrigger>
                    <AccordionContent>Nested child content</AccordionContent>
                  </AccordionItem>
                </Accordion>
              </AccordionContent>
            </AccordionItem>
          </Accordion>
        </section>
      </main>
    </ThemeProvider>
  );
}

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <Harness />
  </React.StrictMode>
);
