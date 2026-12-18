import { useEffect, useMemo, useRef, useState } from "react";
import {
  EntityFormService,
  InAppWorkspaceAdapter,
  InWindowPopupHost,
  MemoryWorkspaceStateStore,
  WorkspaceShell,
  useWorkspaceSnapshot,
  type EntityFormPresentationMetadata
} from "@eaos/entity-workspace";
import type { TenantApplicationCode } from "../application-context/contracts";
import { useRouter } from "../router/Router";
import { hostRuntimePath, runtimePath } from "../router/routes";
import { useCustomerEntry } from "../entry/customerEntry";
import { deleteRecord, loadDashboard, loadEntitlement, loadListPreference, loadLookups, loadMetadata, loadRecord, loadRecords, loadVerificationKey, runCommand, saveListPreference, saveRecord, RuntimeApiError, type RuntimeDashboard } from "../engines/api";
import { CommerceDashboard } from "./CommerceDashboard";
import { guardStoredEntitlement, readActiveUser, storeEntitlement, verifySnapshot } from "../engines/authorization";
import { FavouriteButton } from "../favourites/FavouriteButton";
import { favouriteScope } from "../favourites/store";
import { MenuEngine, ListViewEngine } from "../engines/MenuList";
import { settingsUserId } from "../shell/application-identity";
import { useShellNavigation } from "../shell/navigation-host";
import { FormViewEngine, type FormServices } from "../engines/FormView";
import { cloneValues, defaultPreference, mergePreference, stageClone, takeClone } from "../engines/listPresentation";
import type { ListViewPreference, RuntimeDocument, RuntimeEntity, RuntimeLookup, RuntimeMenu, RuntimeRecord, SaveBody } from "../engines/types";

const workspaceMetadata: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  defaults: {
    mode: "workspace",
    target: "current-window",
    reusePolicy: "reuse-workspace",
    chrome: { sidebar: "hidden", applicationHeader: "compact", informationBar: "hidden", breadcrumb: "hidden", workspaceTabs: "hidden" },
    window: { state: "maximized", sizeProfile: "large", resizable: true, rememberState: false }
  }
};

export function RuntimeScreen({
  hostUrl,
  fetchImpl,
  applicationCode,
  instanceId,
  entityKey,
  operation,
  recordId
}: {
  hostUrl: string;
  fetchImpl?: typeof fetch;
  applicationCode: TenantApplicationCode;
  instanceId: string;
  entityKey: string | null;
  operation: "list" | "create" | "edit" | "view";
  recordId?: string;
}) {
  const { navigate } = useRouter();
  const customer = useCustomerEntry();
  function address(entity?: string, action?: "create" | "edit" | "view", id?: string) {
    return customer ? hostRuntimePath(entity, action, id) : runtimePath(applicationCode, instanceId, entity, action, id);
  }
  const [documentState, setDocumentState] = useState<RuntimeDocument | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [rows, setRows] = useState<RuntimeRecord[]>([]);
  const [total, setTotal] = useState(0);
  const [listStatus, setListStatus] = useState<"loading" | "ready" | "error">("loading");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [filters, setFilters] = useState<Record<string, string>>({});
  const [listPreference, setListPreference] = useState<ListViewPreference | null>(null);
  const [preferenceReady, setPreferenceReady] = useState(false);
  const [reloadKey, setReloadKey] = useState(0);
  const [cloneDefaults, setCloneDefaults] = useState<Record<string, string>>({});
  const [dashboard, setDashboard] = useState<RuntimeDashboard | null>(null);
  const [dashboardStatus, setDashboardStatus] = useState<"loading" | "ready" | "error">("loading");
  const preferenceDirty = useRef(false);
  const [selected, setSelected] = useState<string[]>([]);
  const [lookups, setLookups] = useState<Record<string, RuntimeLookup[]>>({});
  const [loaded, setLoaded] = useState<RuntimeRecord | null>(null);
  const [formReady, setFormReady] = useState(false);
  const submitRef = useRef<(() => Promise<{ recordId: string }>) | null>(null);
  const documentRef = useRef<RuntimeDocument | null>(null);
  const pendingPath = useRef<string | null>(null);
  documentRef.current = documentState;

  const [service] = useState(() => new EntityFormService({
    context: {
      tenantId: "server-instance",
      applicationId: applicationCode === "commerce" ? "druchi-commerce" : "druchi-academy",
      applicationInstanceId: instanceId,
      userId: "development-user",
      origin: window.location.origin
    },
    platform: "web",
    adapter: new InAppWorkspaceAdapter(),
    store: new MemoryWorkspaceStateStore(),
    popupHost: new InWindowPopupHost(),
    applicationCode,
    metadataFor: () => workspaceMetadata,
    authorize: async (request) => {
      const entity = documentRef.current?.entities.find((item) => item.id === request.entityId);
      if (!entity) return { allowed: false, reason: "This entity is not active for the application." };
      if (request.operation === "create" && !entity.list.allowCreate && !entity.saveCommand) return { allowed: false, reason: "Create is not allowed." };
      if (request.operation === "edit" && !entity.list.allowEdit && !entity.saveCommand) return { allowed: false, reason: "Edit is not allowed." };
      return { allowed: true };
    },
    saveForm: async () => {
      if (!submitRef.current) throw new Error("The form is not ready to save.");
      return submitRef.current();
    }
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  const entity = documentState?.entities.find((item) => entityKey != null && item.routeKeys.includes(entityKey)) ?? null;
  const menuItem = documentState?.menus.find((item) => item.routeKey === entityKey) ?? null;
  const effective = operation === "list" && menuItem?.open === "create" ? "create" : operation;
  const defaults = entity && entityKey ? entity.routeDefaults[entityKey] : undefined;
  const createDefaults = useMemo(
    () => (effective === "create" ? { ...(defaults ?? {}), ...cloneDefaults } : undefined),
    [effective, defaults, cloneDefaults]
  );

  useEffect(() => {
    if (applicationCode !== "commerce" || entityKey) return;
    let cancelled = false;
    setDashboardStatus("loading");
    void loadDashboard(hostUrl, fetchImpl, instanceId, applicationCode).then((result) => {
      if (cancelled) return;
      setDashboard(result);
      setDashboardStatus("ready");
    }).catch((reason) => {
      if (cancelled) return;
      setDashboardStatus("error");
      setError(reason instanceof Error ? reason.message : "The dashboard could not be loaded.");
    });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl, instanceId, applicationCode, entityKey]);

  useEffect(() => {
    let cancelled = false;
    setError(null);
    void loadMetadata(hostUrl, fetchImpl, instanceId, applicationCode).then((document) => {
      if (!cancelled) setDocumentState(document);
    }).catch((reason) => {
      if (!cancelled) setError(reason instanceof Error ? reason.message : "The application metadata could not be loaded.");
    });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl, instanceId, applicationCode]);

  useEffect(() => {
    let cancelled = false;
    void (async () => {
      try {
        const [snapshot, key] = await Promise.all([
          loadEntitlement(hostUrl, fetchImpl, instanceId, applicationCode),
          loadVerificationKey(hostUrl, fetchImpl)
        ]);
        if (cancelled) return;
        const encoded = JSON.stringify(snapshot);
        const userId = typeof snapshot.eaosUserId === "string" ? snapshot.eaosUserId : undefined;
        if (await verifySnapshot(encoded, key.publicKey, key.keys)) storeEntitlement(encoded, key.publicKey, userId, key.keys);
      } catch {
        // Keep the last verified snapshot. Online calls still use the server.
      }
    })();
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl, instanceId, applicationCode]);

  useEffect(() => {
    if (!entity || effective !== "list") return;
    let cancelled = false;
    preferenceDirty.current = false;
    setPreferenceReady(false);
    const fallback = defaultPreference(entity);
    void loadListPreference(hostUrl, fetchImpl, instanceId, applicationCode, entity.routeKeys[0] ?? entityKey ?? "").then((saved) => {
      if (cancelled) return;
      setListPreference(mergePreference(entity, saved));
      setPreferenceReady(true);
    }).catch(() => {
      if (cancelled) return;
      setListPreference(fallback);
      setPreferenceReady(true);
    });
    return () => { cancelled = true; };
  }, [entity, effective, hostUrl, fetchImpl, instanceId, applicationCode, entityKey]);

  useEffect(() => {
    if (!entity || effective !== "list" || !preferenceReady || !listPreference) return;
    let cancelled = false;
    setListStatus("loading");
    const sorts = listPreference.sorts;
    const primary = sorts[0];
    const group = listPreference.grouping[0];
    const pageSize = listPreference.pageSize;
    void loadRecords(hostUrl, fetchImpl, instanceId, applicationCode, entity.routeKeys[0] ?? entityKey ?? "", {
      search,
      sort: primary?.id ?? "",
      direction: primary?.direction ?? "asc",
      sorts,
      group,
      page,
      pageSize,
      filters
    }).then((result) => {
      if (cancelled) return;
      setRows(result.items);
      setTotal(result.total);
      setListStatus("ready");
    }).catch((reason) => {
      if (cancelled) return;
      setListStatus("error");
      setError(reason instanceof Error ? reason.message : "The list could not be loaded.");
    });
    return () => { cancelled = true; };
  }, [entity, effective, preferenceReady, listPreference?.sorts, listPreference?.grouping, listPreference?.pageSize, search, page, filters, reloadKey, hostUrl, fetchImpl, instanceId, applicationCode, entityKey]);

  useEffect(() => {
    if (!entity || !preferenceReady || !listPreference || !preferenceDirty.current || effective !== "list") return;
    const routeKey = entity.routeKeys[0] ?? entityKey ?? "";
    const handle = window.setTimeout(() => {
      void saveListPreference(hostUrl, fetchImpl, instanceId, applicationCode, routeKey, listPreference).catch((reason) => {
        setError(reason instanceof Error ? reason.message : "The list preferences could not be saved.");
      });
    }, 400);
    return () => window.clearTimeout(handle);
  }, [entity, entityKey, effective, preferenceReady, listPreference, hostUrl, fetchImpl, instanceId, applicationCode]);

  useEffect(() => {
    if (!entity) return;
    let cancelled = false;
    for (const field of entity.fields.filter((item) => item.lookupEntityId)) {
      void loadLookups(hostUrl, fetchImpl, instanceId, applicationCode, entity.routeKeys[0] ?? "", field.id).then((items) => {
        if (!cancelled && field.lookupEntityId) setLookups((current) => ({ ...current, [field.lookupEntityId!]: items }));
      }).catch(() => undefined);
    }
    return () => { cancelled = true; };
  }, [entity, hostUrl, fetchImpl, instanceId, applicationCode]);

  useEffect(() => {
    if (!entity || effective === "list") {
      setFormReady(false);
      return;
    }
    let cancelled = false;
    setFormReady(false);
    void (async () => {
      const record = effective === "create" || !recordId ? null : await loadRecord(hostUrl, fetchImpl, instanceId, applicationCode, entity.routeKeys[0] ?? "", recordId);
      if (cancelled) return;
      const staged = effective === "create" ? takeClone(entity.id) ?? {} : {};
      setCloneDefaults(staged);
      setLoaded(record);
      await service.open({
        applicationId: applicationCode === "commerce" ? "druchi-commerce" : "druchi-academy",
        entityId: entity.id,
        operation: effective,
        recordId: record?.id,
        title: entity.name,
        initialValues: { ...(record?.values ?? {}), ...staged }
      });
      if (!cancelled) setFormReady(true);
    })().catch((reason) => {
      if (!cancelled) setError(reason instanceof Error ? reason.message : "The form could not be opened.");
    });
    return () => { cancelled = true; };
  }, [entity, effective, recordId, service, hostUrl, fetchImpl, instanceId, applicationCode]);

  useEffect(() => {
    if (formReady && effective !== "list" && snapshot.forms.length === 0) {
      setFormReady(false);
      navigate(address(entityKey ?? undefined));
    }
  }, [formReady, effective, snapshot.forms.length, navigate, applicationCode, instanceId, entityKey]);

  const services = useMemo<FormServices>(() => {
    function refreshLookupOptions(lookupEntityId: string) {
      const document = documentRef.current;
      if (!document) return;
      for (const source of document.entities) {
        for (const field of source.fields) {
          if (field.lookupEntityId !== lookupEntityId) continue;
          void loadLookups(hostUrl, fetchImpl, instanceId, applicationCode, source.routeKeys[0] ?? "", field.id).then((items) => {
            setLookups((current) => ({ ...current, [lookupEntityId]: items }));
          }).catch(() => undefined);
        }
      }
    }
    return {
      lookups,
      ensureLookup: (lookupEntityId) => {
        refreshLookupOptions(lookupEntityId);
      },
      query: async (routeKey) => (await loadRecords(hostUrl, fetchImpl, instanceId, applicationCode, routeKey, { pageSize: 100 })).items,
      save: async (target, body, id) => {
        await guardStoredEntitlement(instanceId, target.entitlement ?? null, "write", target.permission);
        const saved = await saveRecord(hostUrl, fetchImpl, instanceId, applicationCode, target.routeKeys[0] ?? "", body, id);
        refreshLookupOptions(target.id);
        setReloadKey((current) => current + 1);
        return saved;
      },
      command: async (target, commandId, body) => {
        const action = target.actions.find((item) => item.commandId === commandId);
        await guardStoredEntitlement(instanceId, action?.entitlement ?? target.entitlement ?? null, "admin", action?.permission ?? target.permission);
        const saved = await runCommand(hostUrl, fetchImpl, instanceId, applicationCode, target.routeKeys[0] ?? "", commandId, body);
        refreshLookupOptions(target.id);
        setReloadKey((current) => current + 1);
        return saved;
      }
    };
  }, [lookups, hostUrl, fetchImpl, instanceId, applicationCode]);

  async function openMenu(menu: RuntimeMenu) {
    const path = address(menu.routeKey ?? undefined, menu.open === "create" ? "create" : undefined);
    const active = snapshot.forms.find((form) => form.dirty);
    if (active) {
      pendingPath.current = path;
      await service.close(active.formInstanceId);
      return;
    }
    navigate(path);
  }

  useEffect(() => {
    if (pendingPath.current && snapshot.forms.length === 0) {
      const path = pendingPath.current;
      pendingPath.current = null;
      navigate(path);
    }
  }, [snapshot.forms.length, navigate]);

  const labels = entity ? Object.fromEntries(entity.fields.filter((field) => field.lookupEntityId).map((field) => [
    field.id,
    Object.fromEntries((lookups[field.lookupEntityId ?? ""] ?? []).map((item) => [item.id, item.label]))
  ])) : {};

  const favourite = entity && entityKey ? (
    <FavouriteButton
      scope={favouriteScope(settingsUserId(), applicationCode, instanceId)}
      entityId={entityKey}
      entityName={entity.name}
      operation={effective}
      listPath={address(entityKey)}
      createPath={address(entityKey, "create")}
    />
  ) : null;
  const menu = documentState ? (
    <MenuEngine menus={documentState.menus} activeRoute={entityKey} access={{ permissions: documentState.permissions, entitlements: documentState.entitlements }} onOpen={(menuItem) => void openMenu(menuItem)} onHome={applicationCode === "commerce" ? () => navigate(address()) : undefined} />
  ) : null;
  const hosted = useShellNavigation(menu, documentState !== null, `${entityKey ?? ""}:${documentState?.menus.map((item) => item.id).join(",") ?? ""}`);

  return (
    <div className={hosted ? "runtime-shell is-menu-hosted" : "runtime-shell"}>
      {hosted ? null : menu}
      <div>
        {error ? <p className="notice error" role="alert">{error}</p> : null}
        {!documentState && !error ? <p role="status">Loading application metadata…</p> : null}
        {documentState && !entityKey && applicationCode === "commerce" ? <CommerceDashboard status={dashboardStatus} error={error} dashboard={dashboard} /> : null}
        {documentState && !entityKey && applicationCode !== "commerce" ? <section className="page-heading"><h1>DruChi Academy</h1><p>Choose a menu entry. Lists and forms are generated from the active plugins.</p></section> : null}
        {documentState && entityKey && !entity ? <p className="notice error" role="alert">This entry is not available for the active plugins.</p> : null}
        {entity && effective === "list" && !listPreference ? <p role="status">Loading.</p> : null}
        {entity && effective === "list" && listPreference ? (
          <ListViewEngine
            entity={entity}
            rows={rows}
            total={total}
            page={page}
            pageSize={listPreference.pageSize}
            search={search}
            sort={listPreference.sorts[0]?.id ?? ""}
            direction={listPreference.sorts[0]?.direction ?? "asc"}
            filters={filters}
            selected={selected}
            status={listStatus}
            error={error}
            labels={labels}
            preference={listPreference}
            onSearch={(value) => { setSearch(value); setPage(1); }}
            onSort={() => undefined}
            onFilter={(fieldId, value) => { setFilters((current) => ({ ...current, [fieldId]: value })); setPage(1); }}
            onFilters={(next) => { setFilters(next); setPage(1); }}
            onPage={setPage}
            onToggle={() => undefined}
            onToggleAll={() => undefined}
            onSelected={setSelected}
            onPreferenceChange={(next) => { preferenceDirty.current = true; setListPreference(next); }}
            onCreate={entity.list.allowCreate ? () => navigate(address(entityKey ?? undefined, "create")) : undefined}
            onOpen={(action, row) => navigate(address(entityKey ?? undefined, action, row.id))}
            onClone={entity.list.allowClone ? (row) => { stageClone(entity.id, cloneValues(entity, row)); navigate(address(entityKey ?? undefined, "create")); } : undefined}
            onDelete={entity.list.allowDelete ? (row) => void removeRecord(entity, row) : undefined}
            onAction={(actionId, chosen) => void runBulk(entity, actionId, chosen)}
            titleAction={favourite}
          />
        ) : null}
        {entity && effective !== "list" ? (
          <WorkspaceShell
            snapshot={snapshot}
            onActivate={(id) => service.manager.focus(id)}
            onCloseForm={(id) => void service.close(id)}
            onCloseWorkspace={() => navigate(address(entityKey ?? undefined))}
            onSave={(id) => void service.save(id)}
            onSaveAndClose={(id) => void service.manager.saveAndClose(id)}
            onAddAnother={(id) => void service.manager.addAnother(id)}
            onCancel={() => { pendingPath.current = null; service.manager.cancelGuard(); }}
            onDiscard={() => void service.manager.confirmGuard("discard")}
            onConfirmSave={() => void service.manager.confirmGuard("save")}
            titleActions={favourite}
            renderForm={(form) => (
              <FormViewEngine
                entity={entity}
                entities={documentState?.entities ?? []}
                mode={form.operation}
                record={form.recordId && loaded?.id === form.recordId ? loaded : null}
                defaults={form.operation === "create" ? createDefaults : undefined}
                services={services}
                onDirty={(dirty) => service.manager.markDirty(form.formInstanceId, dirty)}
                onBind={(submit) => { submitRef.current = submit; }}
              />
            )}
          />
        ) : null}
      </div>
    </div>
  );

  async function removeRecord(target: RuntimeEntity, row: RuntimeRecord) {
    try {
      await guardStoredEntitlement(instanceId, target.entitlement ?? null, "write", target.list.deletePermission ?? target.permission);
      await deleteRecord(hostUrl, fetchImpl, instanceId, applicationCode, target.routeKeys[0] ?? "", row.id);
      setSelected((current) => current.filter((id) => id !== row.id));
      setReloadKey((current) => current + 1);
    } catch (reason) {
      setError(reason instanceof RuntimeApiError ? reason.message : reason instanceof Error ? reason.message : "The record was not deleted.");
    }
  }

  async function runBulk(target: RuntimeEntity, actionId: string, chosen: readonly RuntimeRecord[]) {
    const action = target.actions.find((item) => item.id === actionId);
    if (!action) return;
    try {
      await guardStoredEntitlement(instanceId, action.entitlement ?? target.entitlement ?? null, "admin", action.permission ?? target.permission);
      for (const row of chosen) {
        const body: SaveBody = { version: row.version, values: { id: row.id }, details: {} };
        await runCommand(hostUrl, fetchImpl, instanceId, applicationCode, target.routeKeys[0] ?? "", action.commandId, body);
      }
      setSelected([]);
      setPage(1);
      setSearch((current) => current);
    } catch (reason) {
      setError(reason instanceof RuntimeApiError ? reason.message : "The action was rejected.");
    }
  }
}
