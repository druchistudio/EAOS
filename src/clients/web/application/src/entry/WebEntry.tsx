import { Suspense, lazy, useEffect, useState, type ReactNode } from "react";
import { Button } from "@eaos/ui";
import { isAdminLayoutTemplateId } from "@eaos/ui/layout";
import { ApplicationRuntimeHost, registrationByCode } from "@eaos/ui/runtime";
import { NavigationHostProvider } from "../shell/navigation-host";
import type { TenantApplicationCode } from "../application-context/contracts";
import { OnboardingScreen } from "../onboarding/OnboardingScreen";
import { hostRuntimePath, type AppRoute } from "../router/routes";
import { useRouter } from "../router/Router";
import { ApplicationPanelChrome } from "../favourites/ApplicationPanelChrome";
import { favouriteScope } from "../favourites/store";
import { readSessionIdentity } from "../engines/authorization";
import { ApplicationHomeMenu } from "../shell/ApplicationHomeMenu";
import { useApplicationLayout } from "../shell/use-application-layout";
import { accountDisplayName, accountInitials, contextCrumbs, pageLabel, settingsUserId, signOutApplication, subscriptionBranding, takeSignOutNotice } from "../shell/application-identity";
const RuntimeScreen = lazy(() => import("../runtime/RuntimeScreen").then((module) => ({ default: module.RuntimeScreen })));
import { LoginKit, type LoginClient } from "@eaos/identity-ui-kit";
import { CustomerEntryProvider } from "./customerEntry";
import { changeIdentityPassword, clearIdentitySession, LaunchApiError, openIdentitySession, readIdentityAccess, readRestrictedToken, requestIdentityRecovery, resetIdentityPassword, resolveHost, signInWithPassword, signOutIdentity, type OpenedWorkspace, type PublicHost } from "./discoveryApi";
import { captureReturnPath, dismissSessionExpired, subscribeSessionExpiry, takeReturnPath } from "./sessionExpiry";
import { bindLocalInstances, grantVerifiedAccess, reconcileAuthentication } from "../runtime/authenticationReconciliation";
import { InstanceDatabaseSet } from "../runtime/instanceDatabase";
import { productName } from "./productIdentity";
function isRuntimeCode(code: string): code is TenantApplicationCode {
  return code === "commerce" || code === "academy";
}

export function WebEntry({
  route,
  hostUrl,
  fetchImpl,
  saasUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL ?? "http://localhost:5088"
}: {
  route: Extract<AppRoute, { kind: "entry" | "host-runtime" | "onboarding" }>;
  hostUrl: string;
  fetchImpl?: typeof fetch;
  saasUrl?: string;
}) {
  const [host, setHost] = useState<PublicHost | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [offline, setOffline] = useState(false);
  const [workspace, setWorkspace] = useState<OpenedWorkspace | null>(null);
  const [databases] = useState(() => {
    const created = new InstanceDatabaseSet();
    bindLocalInstances(created);
    return created;
  });
  const [authenticated, setAuthenticated] = useState(() => readIdentityAccess() !== null);
  const [restricted, setRestricted] = useState(() => readRestrictedToken() !== null);
  const [shellMenu, setShellMenu] = useState<ReactNode>(null);
  const [signOutNotice] = useState(() => takeSignOutNotice());
  const [sessionExpiredOpen, setSessionExpiredOpen] = useState(false);
  const { navigate } = useRouter();
  const layoutApplication = workspace && isRuntimeCode(workspace.applicationCode) ? workspace.applicationCode : null;
  const layout = useApplicationLayout(layoutApplication, workspace?.instanceId ?? null, saasUrl, fetchImpl);

  function clearAuthenticatedSurface(): void {
    setWorkspace(null);
    setAuthenticated(false);
    setRestricted(false);
    setShellMenu(null);
    setError(null);
  }

  useEffect(() => subscribeSessionExpiry(setSessionExpiredOpen), []);

  useEffect(() => {
    let cancelled = false;
    setOffline(false);
    resolveHost(hostUrl, fetchImpl)
      .then((resolved) => { if (!cancelled) setHost(resolved); })
      .catch((reason: unknown) => {
        if (cancelled) return;
        if (reason instanceof LaunchApiError && reason.code === "network") setOffline(true);
        setError(reason instanceof Error ? reason.message : "This address could not be resolved.");
      });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl]);

  useEffect(() => {
    if (!authenticated || host?.kind !== "instance" || !host.instanceId) return;
    let cancelled = false;
    openIdentitySession(hostUrl, fetchImpl)
      .then(() => {
        if (cancelled || !host.instanceId || !host.tenantId) return;
        try {
          grantVerifiedAccess(databases, { tenantId: host.tenantId, applicationCode: host.applicationCode, instanceId: host.instanceId });
        } catch {
          // The server session stands. An id that cannot own a local database cannot queue protected work.
        }
        setWorkspace({
          instanceId: host.instanceId,
          tenantId: host.tenantId,
          applicationCode: host.applicationCode,
          applicationName: productName(host.applicationCode),
          organizationName: productName(host.applicationCode),
          displayName: productName(host.applicationCode),
          availability: host.availability
        });
      })
      .catch((reason: unknown) => {
        if (cancelled) return;
        if (reason instanceof LaunchApiError && reason.code === "network") {
          setOffline(true);
          return;
        }
        if (host.instanceId && host.tenantId) {
          try {
            databases.open({ tenantId: host.tenantId, applicationCode: host.applicationCode, instanceId: host.instanceId });
            reconcileAuthentication(databases, host.instanceId, reason instanceof LaunchApiError ? reason.code : "invalid-session");
          } catch {
            // An instance id that cannot own a local database stays unable to queue protected work.
          }
        }
        if (reason instanceof LaunchApiError && reason.code === "password-change-required") {
          setAuthenticated(false);
          setRestricted(true);
          return;
        }
        setAuthenticated(false);
        setError(reason instanceof Error ? reason.message : "This workspace could not be opened.");
      });
    return () => { cancelled = true; };
  }, [authenticated, databases, host, hostUrl, fetchImpl]);

  if (offline) return <Status title="Network unavailable" message="The application could not reach EAOS. Check the connection and try again." />;
  if (error && host === null) return <Status title="Address not available" message={error} />;
  if (host === null) return <p className="entry-status" role="status">Resolving this address…</p>;

  if (host.kind !== "instance" || route.kind === "onboarding") {
    if (host.kind === "instance") return <Status title={productName(host.applicationCode)} message="This address opens an existing workspace." />;
    return (
      <div className="entry-frame">
        <OnboardingScreen hostUrl={hostUrl} fetchImpl={fetchImpl} onlyApplication={isRuntimeCode(host.applicationCode) ? host.applicationCode : null} productLabel={productName(host.applicationCode)} />
      </div>
    );
  }

  if (!workspace) {
    return (
      <div className="entry-frame">
        {signOutNotice ? <p className="notice error" role="alert">{signOutNotice}</p> : null}
        {error ? <p className="notice error" role="alert">{error}</p> : null}
        {authenticated ? <p className="entry-status" role="status">Opening {productName(host.applicationCode)}…</p> : (
          <InstanceLogin
            applicationName={productName(host.applicationCode)}
            hostUrl={hostUrl}
            fetchImpl={fetchImpl}
            restricted={restricted}
            onAuthenticated={() => {
              setRestricted(false);
              setAuthenticated(true);
              const returnPath = takeReturnPath();
              if (returnPath) navigate(returnPath);
            }}
          />
        )}
        <SessionExpiredDialog
          open={sessionExpiredOpen}
          onCancel={() => dismissSessionExpired()}
          onConfirm={() => {
            captureReturnPath();
            clearIdentitySession();
            dismissSessionExpired();
            clearAuthenticatedSurface();
            navigate("/");
          }}
        />
      </div>
    );
  }

  if (!isRuntimeCode(workspace.applicationCode)) {
    return <Status title={workspace.applicationName} message="This workspace is authorized. Its application runtime is not part of this deployment." />;
  }

  const applicationCode = workspace.applicationCode;
  const entityKey = route.kind === "host-runtime" ? route.entityKey : null;
  const operation = route.kind === "host-runtime" ? route.operation : "list";
  const recordId = route.kind === "host-runtime" ? route.recordId : undefined;
  const name = productName(workspace.applicationCode);
  const userName = accountDisplayName();
  const homeHref = hostRuntimePath();
  return (
    <CustomerEntryProvider value={{ applicationCode, instanceId: workspace.instanceId }}>
      <ApplicationPanelChrome
        scope={favouriteScope(settingsUserId(), applicationCode, workspace.instanceId)}
        identity={{
          tenant: workspace.organizationName,
          application: workspace.applicationName,
          firm: workspace.displayName,
          instance: workspace.instanceId,
          layoutTemplate: layout.active.name
        }}
        hostUrl={hostUrl}
        fetchImpl={fetchImpl}
        layoutTemplateId={layout.active.id}
        layoutMessage={layout.message}
        onLayoutTemplate={(templateId) => {
          if (!isAdminLayoutTemplateId(templateId)) return;
          layout.setDraft(templateId);
          void layout.publish(templateId);
        }}
      >
      {(chrome) => (
      <ApplicationRuntimeHost
        registration={{
          ...registrationByCode(applicationCode),
          identity: { code: applicationCode, displayName: name, mark: registrationByCode(applicationCode).identity.mark ?? name.slice(0, 1) },
          layoutTemplateId: layout.active.id,
          panel: true
        }}
        templateId={layout.active.id}
        interfaceZoom={chrome.interfaceZoom}
        showPanel
        branding={subscriptionBranding(readSessionIdentity().planName)}
        breadcrumbs={[{ label: name }]}
        contextTitle={workspace.organizationName}
        contextCrumbs={contextCrumbs(homeHref, name, entityKey ? pageLabel(entityKey) : null)}
        onContextNavigate={navigate}
        workspace={null}
        profile={{ initials: accountInitials(userName), name: userName }}
        onSignOut={() => {
          void signOutApplication(hostUrl, fetchImpl, (path) => {
            clearAuthenticatedSurface();
            navigate(path);
          });
        }}
        navigation={shellMenu ?? (applicationCode === "commerce" ? <ApplicationHomeMenu href={homeHref} navigate={navigate} active={entityKey === null} /> : undefined)}
        infoPinned={chrome.pinned}
        onToggleInfoPin={chrome.onTogglePin}
        panel={chrome.panel}
        style={chrome.style}
        markers={chrome.markers}
      >
        <NavigationHostProvider value={setShellMenu}>
          <Suspense fallback={<p role="status">Loading application module…</p>}><RuntimeScreen hostUrl={hostUrl} fetchImpl={fetchImpl} applicationCode={applicationCode} instanceId={workspace.instanceId} entityKey={entityKey} operation={operation} recordId={recordId} /></Suspense>
        </NavigationHostProvider>
      </ApplicationRuntimeHost>
      )}
      </ApplicationPanelChrome>
      <SessionExpiredDialog
        open={sessionExpiredOpen}
        onCancel={() => dismissSessionExpired()}
        onConfirm={() => {
          captureReturnPath();
          clearIdentitySession();
          dismissSessionExpired();
          clearAuthenticatedSurface();
          navigate("/");
        }}
      />
    </CustomerEntryProvider>
  );
}

function SessionExpiredDialog({ open, onCancel, onConfirm }: { open: boolean; onCancel: () => void; onConfirm: () => void }) {
  if (!open) return null;
  return (
    <div className="runtime-backdrop">
      <div className="runtime-popup" role="dialog" aria-modal="true" aria-label="Session expired">
        <h2>Session expired</h2>
        <p>Your session has expired. Please sign in again to continue.</p>
        <div className="actions">
          <Button type="button" onClick={onConfirm}>OK</Button>
          <Button type="button" variant="outline" onClick={onCancel}>Cancel</Button>
        </div>
      </div>
    </div>
  );
}

function InstanceLogin({
  applicationName,
  hostUrl,
  fetchImpl,
  restricted,
  onAuthenticated
}: {
  applicationName: string;
  hostUrl: string;
  fetchImpl?: typeof fetch;
  restricted: boolean;
  onAuthenticated: () => void;
}) {
  const client: LoginClient = {
    signIn: (username, password) => signInWithPassword(hostUrl, fetchImpl, username, password),
    changePassword: (currentPassword, nextPassword) => changeIdentityPassword(hostUrl, fetchImpl, currentPassword, nextPassword),
    requestRecovery: (username) => requestIdentityRecovery(hostUrl, fetchImpl, username),
    resetPassword: (username, token, nextPassword) => resetIdentityPassword(hostUrl, fetchImpl, username, token, nextPassword),
    signOut: () => signOutIdentity(hostUrl, fetchImpl)
  };
  return (
    <LoginKit
      branding={{ applicationName }}
      client={client}
      methods={{ password: true }}
      initialScreen={restricted ? "forced-password-change" : "sign-in"}
      onAuthenticated={onAuthenticated}
    />
  );
}

function Status({ title, message }: { title: string; message: string }) {
  return (
    <section className="entry-frame">
      <div className="entry-card">
        <h1>{title}</h1>
        <p role="alert">{message}</p>
      </div>
    </section>
  );
}
