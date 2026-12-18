import React, { useEffect, useState, type CSSProperties, type ReactNode } from "react";
import { Button } from "./button";
import { Input } from "./input";
import { Label } from "./label";
import { Select } from "./select";
import { captionTextStyle, inputTextStyle } from "./form-control";

export type PageToken = number | "ellipsis";

/** Numbered pages with ellipses. Example at page 26 of 52: 1 2 3 … 25 26 27 … 50 51 52. */
export function paginationItems(current: number, totalPages: number): PageToken[] {
  const total = Math.max(1, Math.floor(totalPages));
  const page = Math.min(Math.max(1, Math.floor(current)), total);
  if (total <= 9) return Array.from({ length: total }, (_, index) => index + 1);
  const wanted = [1, 2, 3, page - 1, page, page + 1, total - 2, total - 1, total];
  const pages = [...new Set(wanted.filter((value) => value >= 1 && value <= total))].sort((left, right) => left - right);
  const items: PageToken[] = [];
  for (let index = 0; index < pages.length; index += 1) {
    const value = pages[index]!;
    const previous = pages[index - 1];
    if (previous !== undefined && value - previous > 1) items.push("ellipsis");
    items.push(value);
  }
  return items;
}

export function paginationSummary(page: number, pageSize: number, total: number | null, visibleCount: number): string {
  if (total === null) return `Page ${page}.`;
  const size = Math.max(1, pageSize);
  const pages = Math.max(1, Math.ceil(total / size));
  const format = (value: number) => value.toLocaleString("en-US");
  if (total <= 0 || visibleCount <= 0) return `Showing 0 of ${format(Math.max(0, total))} rows | Page ${page} of ${pages}`;
  const start = (page - 1) * size + 1;
  const end = Math.min(total, start + visibleCount - 1);
  return `Showing ${format(start)}–${format(end)} of ${format(total)} rows | Page ${page} of ${pages}`;
}

function Chevron({ direction }: { direction: "left" | "right" | "first" | "last" }) {
  const points = direction === "left" || direction === "first" ? "15 18 9 12 15 6" : "9 18 15 12 9 6";
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      {direction === "first" || direction === "last" ? <polyline points={direction === "first" ? "11 17 6 12 11 7" : "13 17 18 12 13 7"} /> : null}
      <polyline points={points} />
    </svg>
  );
}

const pagerStyle: CSSProperties = {
  ...captionTextStyle,
  display: "flex",
  flexWrap: "wrap",
  alignItems: "center",
  gap: 8,
  justifyContent: "space-between",
  paddingTop: 3,
  paddingRight: 8,
  paddingBottom: 0,
  paddingLeft: 8,
  marginTop: 4,
  minWidth: 0
};

const pagerControlStyle: CSSProperties = {
  width: "4.75rem",
  minHeight: 0,
  height: "calc(var(--eaos-table-row-height) - 6px)",
  paddingTop: 0,
  paddingBottom: 0
};

const pagerButtonStyle: CSSProperties = {
  minHeight: 0,
  height: "calc(var(--eaos-table-row-height) - 6px)",
  paddingTop: 0,
  paddingBottom: 0
};

export function PaginationBar({
  page,
  pageSize,
  pageCount,
  total,
  visibleCount,
  pageSizeOptions,
  nextDisabled,
  onPaginationChange
}: {
  page: number;
  pageSize: number;
  pageCount: number;
  total: number | null;
  visibleCount: number;
  pageSizeOptions: readonly number[];
  nextDisabled: boolean;
  onPaginationChange: (next: { page: number; pageSize: number }) => void;
}) {
  const [draft, setDraft] = useState(String(page));
  useEffect(() => setDraft(String(page)), [page]);
  const sizes = pageSizeOptions.includes(pageSize) ? pageSizeOptions : [pageSize, ...pageSizeOptions];
  const items = total === null ? paginationItems(page, page) : paginationItems(page, pageCount);
  const atFirst = page <= 1;

  function go(nextPage: number) {
    const bounded = Math.min(Math.max(1, nextPage), Math.max(1, pageCount));
    if (bounded === page) return;
    onPaginationChange({ page: bounded, pageSize });
  }

  function commitDraft() {
    const parsed = Number(draft);
    if (!Number.isInteger(parsed) || parsed < 1 || parsed > pageCount) {
      setDraft(String(page));
      return;
    }
    go(parsed);
  }

  return (
    <nav aria-label="Pagination" className="eaos-table-pager" style={pagerStyle}>
      <style>{`@media (min-width: 1100px) { .eaos-table-pager { flex-wrap: nowrap; } }`}</style>
      <span style={inputTextStyle}>{paginationSummary(page, pageSize, total, visibleCount)}</span>
      <span style={{ display: "inline-flex", flexWrap: "wrap", alignItems: "center", gap: 8 }}>
      <Label style={{ display: "inline-flex", alignItems: "center", gap: 8, whiteSpace: "nowrap" }}>
        Rows per page
        <Select
          aria-label="Rows per page"
          value={String(pageSize)}
          style={pagerControlStyle}
          onValueChange={(value) => onPaginationChange({ page: 1, pageSize: Number(value) })}
        >
          {sizes.map((size) => (
            <option key={size} value={size}>{size}</option>
          ))}
        </Select>
      </Label>
      <span style={{ display: "inline-flex", flexWrap: "wrap", alignItems: "center", gap: 4 }}>
        <PageButton label="First page" disabled={atFirst} onClick={() => go(1)}><Chevron direction="first" /></PageButton>
        <PageButton label="Previous page" disabled={atFirst} onClick={() => go(page - 1)}><Chevron direction="left" /></PageButton>
        {items.map((item, index) => item === "ellipsis" ? (
          <span key={`ellipsis-${index}`} aria-hidden="true" style={{ padding: "0 4px" }}>…</span>
        ) : (
          <Button
            key={item}
            size="sm"
            variant={item === page ? "default" : "outline"}
            aria-current={item === page ? "page" : undefined}
            aria-label={`Page ${item}`}
            style={pagerButtonStyle}
            onClick={() => go(item)}
          >
            {item}
          </Button>
        ))}
        <PageButton label="Next page" disabled={nextDisabled} onClick={() => go(page + 1)}><Chevron direction="right" /></PageButton>
        <PageButton label="Last page" disabled={total === null || nextDisabled} onClick={() => go(pageCount)}><Chevron direction="last" /></PageButton>
        <Input
          aria-label="Page number"
          inputMode="numeric"
          value={draft}
          style={{ ...pagerControlStyle, width: 64 }}
          onValueChange={setDraft}
          onBlur={commitDraft}
          onKeyDown={(event) => {
            if (event.key === "Enter") {
              event.preventDefault();
              commitDraft();
            }
          }}
        />
      </span>
      </span>
    </nav>
  );
}

function PageButton({ label, disabled, onClick, children }: { label: string; disabled: boolean; onClick: () => void; children: ReactNode }) {
  return (
    <Button size="sm" variant="outline" aria-label={label} title={label} disabled={disabled} style={pagerButtonStyle} onClick={onClick}>
      {children}
    </Button>
  );
}
