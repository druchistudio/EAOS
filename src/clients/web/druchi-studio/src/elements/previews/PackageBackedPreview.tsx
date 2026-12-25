import { useState } from "react";
import {
  Accordion, AccordionContent, AccordionItem, AccordionTrigger, AlertDialog,
  Checkbox, DatePicker, Description, Dialog, DropdownMenu, DropdownMenuItem,
  ErrorMessage, Input, Label, Lookup, RadioGroup, RequiredIndicator, Select, Slider,
  Switch, Tabs, TabsContent, TabsList, TabsTrigger, Textarea, Tooltip,
  Button, DataTable, type DataTableColumn
} from "@eaos/ui";
import FormsPreview from "../FormsPreview";

type PreviewRow = { id: string; product: string; stock: number; status: string };
const rows: PreviewRow[] = [
  { id: "p-1", product: "Notebook A5", stock: 124, status: "In stock" },
  { id: "p-2", product: "Pen blue", stock: 58, status: "In stock" },
  { id: "p-3", product: "Marker set", stock: 0, status: "Out of stock" }
];
const columns: DataTableColumn<PreviewRow>[] = [
  { id: "product", header: "Product", accessor: row => row.product },
  { id: "stock", header: "Stock", accessor: row => row.stock, align: "end" },
  { id: "status", header: "Status", accessor: row => row.status }
];

export default function PackageBackedPreview({ itemId, appearance = "light" }: { itemId: string; appearance?: "light" | "dark" }) {
  const [text, setText] = useState("DruChi Commerce");
  const [choice, setChoice] = useState("growth");
  const [checked, setChecked] = useState(true);
  const [enabled, setEnabled] = useState(true);
  const [notes, setNotes] = useState("Content is editable in this live component preview.");
  const [date, setDate] = useState("2026-12-25");
  const [level, setLevel] = useState(3);
  const [tab, setTab] = useState("overview");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [menuAction, setMenuAction] = useState("No action selected");
  switch (itemId) {
    case "alert-dialog":
      return <div className="de-demo-stack"><Button onClick={() => setDialogOpen(true)}>Open confirmation</Button><AlertDialog open={dialogOpen} onOpenChange={setDialogOpen} title="Delete this item?" description="This action is shown as a component preview and will not delete real data." confirmLabel="Confirm" onConfirm={() => setDialogOpen(false)}/></div>;
    case "lookup":
      return <div className="de-demo-stack"><Label>Product lookup</Label><Lookup value={choice} onValueChange={setChoice} options={[{id:"growth",label:"Notebook A5"},{id:"starter",label:"Pen blue"},{id:"enterprise",label:"Marker set"}]} placeholder="Choose a product" searchPlaceholder="Search products..."/><p>Selected ID: {choice}</p></div>;
    case "file-upload":
    case "time-picker":
    case "date-range-picker":
    case "form-field":
    case "form":
    case "field-group":
    case "field-array":
    case "form-section":
    case "form-wizard":
      return <FormsPreview appearance={appearance} focus={itemId} />;
    case "input":
      return <div className="de-demo-stack"><Label htmlFor="package-input">Workspace name</Label><Input id="package-input" value={text} onValueChange={setText}/><Description>Uses the public @eaos/ui Input component.</Description><p>Value: {text}</p></div>;
    case "select":
      return <div className="de-demo-stack"><Label htmlFor="package-select">Subscription plan</Label><Select id="package-select" value={choice} onValueChange={setChoice}><option value="starter">Starter</option><option value="growth">Growth</option><option value="enterprise">Enterprise</option></Select><p>Selected: {choice}</p></div>;
    case "checkbox":
      return <div className="de-demo-stack"><Label><Checkbox value={checked} onValueChange={setChecked}/> Enable notifications</Label><p>{checked ? "Notifications enabled" : "Notifications disabled"}</p></div>;
    case "switch":
      return <div className="de-demo-stack"><Label><Switch value={enabled} onValueChange={setEnabled}/> Automatic stock alerts</Label><p>{enabled ? "On" : "Off"}</p></div>;
    case "textarea":
      return <div className="de-demo-stack"><Label htmlFor="package-textarea">Page introduction</Label><Textarea id="package-textarea" rows={4} value={notes} onValueChange={setNotes}/></div>;
    case "radio-group":
      return <RadioGroup label="Workspace role" value={choice} onValueChange={setChoice} options={[{value:"starter",label:"Viewer"},{value:"growth",label:"Editor"},{value:"enterprise",label:"Administrator"}]}/>;
    case "slider":
      return <Slider label="Priority" min={1} max={5} step={1} value={level} onValueChange={setLevel}/>;
    case "date-picker":
      return <div className="de-demo-stack"><Label htmlFor="package-date">Publication date</Label><DatePicker id="package-date" value={date} onValueChange={setDate}/><p>Selected date: {date || "None"}</p></div>;
    case "label":
      return <div className="de-demo-stack"><Label htmlFor="package-label-input" required>Business name</Label><Input id="package-label-input" value={text} onValueChange={setText}/></div>;
    case "description":
      return <div className="de-demo-stack"><Label htmlFor="package-description-input">Email address</Label><Input id="package-description-input" value="owner@example.com" readOnly/><Description>Use a business email address for account notifications.</Description></div>;
    case "required-indicator":
      return <div className="de-demo-stack"><Label required>GSTIN</Label><p>The required mark includes an accessible text alternative.</p><RequiredIndicator/></div>;
    case "error-message":
      return <div className="de-demo-stack"><Label htmlFor="package-error-input">Email address</Label><Input id="package-error-input" value="invalid-email" invalid readOnly/><ErrorMessage errors="Enter a valid email address."/></div>;
    case "dialog":
      return <div className="de-demo-stack"><Button onClick={() => setDialogOpen(true)}>Open dialog</Button><Dialog open={dialogOpen} onOpenChange={setDialogOpen} aria-label="Component preview"><h2>Review changes</h2><p>This is the actual @eaos/ui Dialog component.</p><Button variant="outline" onClick={() => setDialogOpen(false)}>Close</Button></Dialog></div>;
    case "tabs":
      return <Tabs value={tab} onValueChange={setTab}><TabsList><TabsTrigger value="overview">Overview</TabsTrigger><TabsTrigger value="activity">Activity</TabsTrigger><TabsTrigger value="settings">Settings</TabsTrigger></TabsList><TabsContent value="overview"><p>Workspace summary and key information.</p></TabsContent><TabsContent value="activity"><p>Recent changes and events.</p></TabsContent><TabsContent value="settings"><p>Configure workspace preferences.</p></TabsContent></Tabs>;
    case "accordion":
      return <Accordion type="single" defaultValue="elements"><AccordionItem value="elements"><AccordionTrigger>What is DruChi Elements?</AccordionTrigger><AccordionContent>A governed library of reusable interface components for EAOS applications.</AccordionContent></AccordionItem><AccordionItem value="preview"><AccordionTrigger>What does this preview show?</AccordionTrigger><AccordionContent>The actual exported Accordion, Item, Trigger and Content components.</AccordionContent></AccordionItem></Accordion>;
    case "dropdown-menu":
      return <div className="de-demo-stack"><DropdownMenu trigger={<span className="de-dropdown-trigger">More actions ▾</span>}><DropdownMenuItem onClick={() => setMenuAction("Edit selected")}>Edit</DropdownMenuItem><DropdownMenuItem onClick={() => setMenuAction("Duplicate selected")}>Duplicate</DropdownMenuItem><DropdownMenuItem destructive onClick={() => setMenuAction("Delete selected")}>Delete</DropdownMenuItem></DropdownMenu><p>{menuAction}</p></div>;
    case "tooltip":
      return <Tooltip content="Additional context from the actual @eaos/ui Tooltip."><Button variant="outline">Hover or focus for help</Button></Tooltip>;
    case "data-table":
      return <DataTable label="Inventory preview" data={rows} columns={columns} getRowId={row => row.id} enableRowSelection showPagination={false}/>;
    default:
      return null;
  }
}
