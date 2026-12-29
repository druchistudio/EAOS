import { useState } from "react";
import { FavouriteButton } from "../favourites/FavouriteButton";
import { favouriteScope } from "../favourites/store";
import { settingsUserId } from "../shell/application-identity";
import { runtimePath } from "../router/routes";
import {
  EntityFormService,
  InAppWorkspaceAdapter,
  InWindowPopupHost,
  MemoryWorkspaceStateStore,
  WorkspaceShell,
  readAuthorityFromUrl,
  useWorkspaceSnapshot
} from "@eaos/entity-workspace";
import type { DevelopmentCatalogue, DevelopmentInstance, TenantApplicationCode } from "../application-context/contracts";
import { formPresentationForEntity } from "./models-presentation";

export function EntityWorkspaceScreen({
  catalogue,
  applicationCode,
  instanceId,
  search = ""
}: {
  catalogue: DevelopmentCatalogue;
  applicationCode: TenantApplicationCode;
  instanceId: string;
  search?: string;
}) {
  const authority = readAuthorityFromUrl(search);
  const application = catalogue.applications.find((item) => item.code === applicationCode) ?? null;
  const instance = application?.instances.find((item) => item.instanceId === instanceId) ?? null;
  if (authority.tenantId !== null || authority.accessToken !== null || !application || !instance) {
    return (
      <section className="panel">
        <h1>Entity workspace</h1>
        <p className="notice error" role="alert">This workspace instance is not in the server development catalogue.</p>
      </section>
    );
  }

  return <ReadyWorkspace catalogue={catalogue} applicationCode={applicationCode} instance={instance} />;
}

function ReadyWorkspace({
  catalogue,
  applicationCode,
  instance
}: {
  catalogue: DevelopmentCatalogue;
  applicationCode: TenantApplicationCode;
  instance: DevelopmentInstance;
}) {
  const [service] = useState(() => new EntityFormService({
    context: {
      tenantId: catalogue.tenant.id,
      applicationId: applicationCode === "commerce" ? "druchi-commerce" : "druchi-academy",
      applicationInstanceId: instance.instanceId,
      userId: "development-user",
      origin: window.location.origin
    },
    platform: "web",
    adapter: new InAppWorkspaceAdapter(),
    store: new MemoryWorkspaceStateStore(),
    popupHost: new InWindowPopupHost(),
    applicationCode,
    metadataFor: formPresentationForEntity,
    authorize: async () => ({ allowed: false, reason: "No production entity permission catalogue is registered." })
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  const active = snapshot.forms.find((form) => form.formInstanceId === snapshot.activeFormId) ?? null;
  const titleActions = active ? (
    <FavouriteButton
      scope={favouriteScope(settingsUserId(), applicationCode, instance.instanceId)}
      entityId={active.entityId}
      entityName={active.displayName || active.title || active.entityId}
      operation={active.operation}
      listPath={runtimePath(applicationCode, instance.instanceId, active.entityId)}
      createPath={runtimePath(applicationCode, instance.instanceId, active.entityId, "create")}
    />
  ) : null;
  return (
    <WorkspaceShell
      snapshot={snapshot}
      titleActions={titleActions}
      onActivate={(id) => service.manager.focus(id)}
      onCloseForm={(id) => void service.close(id)}
      onCloseWorkspace={() => service.manager.closeWorkspace()}
      onSave={(id) => void service.save(id)}
      onSaveAndClose={(id) => void service.manager.saveAndClose(id)}
      onAddAnother={(id) => void service.manager.addAnother(id)}
      onCancel={() => service.manager.cancelGuard()}
      onDiscard={() => void service.manager.confirmGuard("discard")}
      onConfirmSave={() => void service.manager.confirmGuard("save")}
      renderForm={() => null}
    />
  );
}
