import { useState } from "react";
import type { ThemeContextName, TokenInputValue } from "@eaos/design-tokens";
import { DataTable, ThemeProvider, type DataTableSortingState } from "@eaos/ui";

type PreviewRow = { id: string; name: string; score: number };

const rows: PreviewRow[] = [
  { id: "1", name: "Ada", score: 2 },
  { id: "3", name: "Cleo", score: 3 },
  { id: "2", name: "Beryl", score: 1 }
];

const columns = [
  { id: "name", header: "Name", accessor: (row: PreviewRow) => row.name, filterVariant: "text" as const },
  { id: "score", header: "Score", accessor: (row: PreviewRow) => row.score, filterVariant: "number" as const }
];

const color = (value: string): TokenInputValue => ({ kind: "color", value });

const themes: Record<ThemeContextName, { title: string; background: string; overrides: Record<string, TokenInputValue> }> = {
  admin: {
    title: "Admin theme",
    background: "#f5f7fb",
    overrides: {
      "color.primary": color("#2563eb"),
      "color.accent": color("#14b8a6"),
      "color.foreground": color("#111111"),
      "color.background": color("#f5f7fb"),
      "color.surface": color("#ffffff"),
      "color.focus": color("#2563eb")
    }
  },
  cms: {
    title: "CMS theme",
    background: "#fdf4ff",
    overrides: {
      "color.primary": color("#7c3aed"),
      "color.accent": color("#c2410c"),
      "color.foreground": color("#111111"),
      "color.background": color("#fdf4ff"),
      "color.surface": color("#fff7ed"),
      "color.focus": color("#7c3aed")
    }
  }
};

export default function DataTablePreview() {
  const [clientSorting, setClientSorting] = useState<DataTableSortingState>([]);
  const [serverSorting, setServerSorting] = useState<DataTableSortingState>([]);

  return (
    <section className="panel" style={{ marginTop: 16 }}>
      <div className="page-heading">
        <div>
          <div className="eyebrow">DRUCHI ELEMENTS</div>
          <h2>DataTable Preview</h2>
          <p>Public DataTable from @eaos/ui. Admin shows client mode. CMS shows server mode.</p>
        </div>
      </div>
      <div className="two-col">
        <ThemeProvider context="admin" mode="applied" contextOverrides={themes.admin.overrides}>
          <h3>{themes.admin.title}</h3>
          <DataTable
            label="Client rows"
            data={rows}
            getRowId={(row) => row.id}
            enableRowSelection
            enableColumnFilters
            enableColumnResizing
            enableColumnCustomization
            sorting={clientSorting}
            onSortingChange={setClientSorting}
            columns={columns}
          />
        </ThemeProvider>
        <ThemeProvider context="cms" mode="applied" contextOverrides={themes.cms.overrides}>
          <h3>{themes.cms.title}</h3>
          <DataTable
            label="Server rows"
            mode="server"
            data={rows}
            rowCount={rows.length}
            getRowId={(row) => row.id}
            sorting={serverSorting}
            onSortingChange={setServerSorting}
            columns={columns}
          />
        </ThemeProvider>
      </div>
    </section>
  );
}
