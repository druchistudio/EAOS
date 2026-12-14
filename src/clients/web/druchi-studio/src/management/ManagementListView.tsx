import { useEffect, useMemo, useRef, useState } from "react";
import { applyListQuery } from "../../../application/src/engines/engine.ts";
import { defaultPreference, displayName, mergePreference } from "../../../application/src/engines/listPresentation.ts";
import { ListViewEngine } from "../../../application/src/engines/MenuList.tsx";
import type { ListViewPreference, RuntimeEntity, RuntimeRecord } from "../../../application/src/engines/types.ts";

export function ManagementListView({
  entity,
  records,
  status,
  error,
  presentation,
  heading = true,
  preferenceUrl,
  preferenceHeaders,
  onOpen,
  onCreate,
  onAction
}: {
  entity: RuntimeEntity;
  records: readonly RuntimeRecord[];
  status: "loading" | "ready" | "error";
  error?: string | null;
  presentation?: "table" | "cards";
  heading?: boolean;
  preferenceUrl?: string;
  preferenceHeaders?: HeadersInit;
  onOpen?: (action: "view" | "edit", row: RuntimeRecord) => void;
  onCreate?: () => void;
  onAction?: (actionId: string, row: RuntimeRecord) => void;
}) {
  const [preference, setPreference] = useState<ListViewPreference>(() => defaultPreference(entity));
  const [search, setSearch] = useState("");
  const [filters, setFilters] = useState<Record<string, string>>({});
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<string[]>([]);
  const [pending, setPending] = useState<{ actionId: string; row: RuntimeRecord; label: string } | null>(null);
  const headersRef = useRef(preferenceHeaders);
  headersRef.current = preferenceHeaders;
  const dirty = useRef(false);
  const loaded = useRef(!preferenceUrl);

  useEffect(() => {
    setPreference(defaultPreference(entity));
    setSearch("");
    setFilters({});
    setPage(1);
    setSelected([]);
    setPending(null);
    dirty.current = false;
    loaded.current = !preferenceUrl;
    if (!preferenceUrl) return;
    let cancelled = false;
    void fetch(preferenceUrl, { headers: { Accept: "application/json", ...headersRef.current } })
      .then(async (response) => {
        if (!response.ok) throw new Error("The saved list preference was not loaded.");
        const body = await response.json() as { preference?: ListViewPreference | null };
        if (!cancelled) setPreference(mergePreference(entity, body.preference));
      })
      .catch(() => {
        if (!cancelled) setPreference(defaultPreference(entity));
      })
      .finally(() => {
        if (!cancelled) loaded.current = true;
      });
    return () => { cancelled = true; };
  }, [entity, preferenceUrl]);

  useEffect(() => {
    if (!preferenceUrl || !loaded.current || !dirty.current) return;
    const timer = window.setTimeout(() => {
      void fetch(preferenceUrl, {
        method: "PUT",
        headers: { Accept: "application/json", "Content-Type": "application/json", ...headersRef.current },
        body: JSON.stringify(preference)
      }).catch(() => undefined);
    }, 400);
    return () => window.clearTimeout(timer);
  }, [preference, preferenceUrl]);

  const queried = useMemo(() => {
    try {
      return { ...applyListQuery(entity, records, {
        search,
        filters,
        sorts: preference.sorts,
        group: preference.grouping[0],
        page,
        pageSize: preference.pageSize
      }), problem: null as string | null };
    } catch (reason) {
      return { items: [] as RuntimeRecord[], total: 0, page: 1, pageSize: preference.pageSize, problem: reason instanceof Error ? reason.message : "The list query was rejected." };
    }
  }, [entity, records, search, filters, preference, page]);

  function updatePreference(next: ListViewPreference) {
    const reset = preference.pageSize !== next.pageSize
      || JSON.stringify(preference.sorts) !== JSON.stringify(next.sorts)
      || JSON.stringify(preference.grouping) !== JSON.stringify(next.grouping);
    dirty.current = true;
    setPreference(next);
    if (reset) setPage(1);
  }

  function runAction(actionId: string, row: RuntimeRecord) {
    const action = entity.actions.find((item) => item.id === actionId);
    if (action?.confirm) {
      setPending({ actionId, row, label: action.label });
      return;
    }
    onAction?.(actionId, row);
  }

  return (
    <>
      <ListViewEngine
        entity={entity}
        rows={queried.items}
        total={queried.total}
        page={queried.page}
        pageSize={queried.pageSize}
        search={search}
        sort={preference.sorts[0]?.id ?? entity.list.defaultSort ?? ""}
        direction={preference.sorts[0]?.direction ?? entity.list.defaultDirection}
        filters={filters}
        selected={selected}
        status={status}
        error={queried.problem ?? error}
        presentation={presentation}
        preference={preference}
        heading={heading}
        onSearch={(value) => { setSearch(value); setPage(1); }}
        onSort={() => undefined}
        onFilter={() => undefined}
        onFilters={(next) => { setFilters(next); setPage(1); }}
        onPage={setPage}
        onToggle={() => undefined}
        onToggleAll={() => undefined}
        onSelected={setSelected}
        onOpen={(action, row) => onOpen?.(action, row)}
        onCreate={entity.list.allowCreate ? onCreate : undefined}
        onPreferenceChange={updatePreference}
        onAction={(actionId, rows) => { const row = rows[0]; if (row) runAction(actionId, row); }}
      />
      {pending ? (
        <div className="runtime-popup" role="dialog" aria-label={pending.label}>
          <p>{pending.label} {displayName(entity, pending.row)}? The server checks that this operation is allowed.</p>
          <div className="actions">
            <button type="button" className="primary" onClick={() => { const current = pending; setPending(null); onAction?.(current.actionId, current.row); }}>{pending.label}</button>
            <button type="button" onClick={() => setPending(null)}>Cancel</button>
          </div>
        </div>
      ) : null}
    </>
  );
}
