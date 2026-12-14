import type { ActiveApplicationContext, DevelopmentCatalogue } from "./contracts";
import type { AppRoute } from "../router/routes";

export function deriveActiveContext(catalogue: DevelopmentCatalogue, route: AppRoute): ActiveApplicationContext {
  const base: ActiveApplicationContext = {
    resolution: catalogue.resolution,
    authoritativeSource: catalogue.authoritativeSource,
    productionAuthentication: catalogue.productionAuthentication,
    tenant: catalogue.tenant,
    application: null,
    firm: null,
    instance: null,
    instanceProblem: "none"
  };
  if (route.kind === "entry" || route.kind === "host-runtime" || route.kind === "not-found" || route.kind === "onboarding") return base;

  const application = catalogue.applications.find((item) => item.code === route.applicationCode) ?? null;
  if (route.kind === "application") {
    return { ...base, application, instanceProblem: "not-selected" };
  }
  if (application === null) {
    return { ...base, instanceProblem: "unknown" };
  }

  const instance = application.instances.find((item) => item.instanceId === route.instanceId) ?? null;
  if (instance === null) {
    const ownedElsewhere = catalogue.applications.some((item) =>
      item.code !== application.code && item.instances.some((candidate) => candidate.instanceId === route.instanceId));
    return {
      ...base,
      application,
      instanceProblem: ownedElsewhere ? "different-application" : "unknown"
    };
  }

  return {
    ...base,
    application,
    firm: { id: instance.firmId, name: instance.firmName },
    instance,
    instanceProblem: "none"
  };
}
