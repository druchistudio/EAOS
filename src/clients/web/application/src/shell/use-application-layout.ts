import { useEffect, useRef, useState } from "react";
import {
  createLayoutTemplateClient,
  layoutTemplateById,
  layoutTemplateScopeId,
  type AdminLayoutTemplate,
  type AdminLayoutTemplateId,
  type StoredLayoutTemplate
} from "@eaos/ui/layout";

export interface ApplicationLayoutState {
  readonly template: AdminLayoutTemplate;
  readonly active: AdminLayoutTemplate;
  readonly scopeId: string | null;
  readonly message: string | null;
  readonly setDraft: (templateId: AdminLayoutTemplateId) => void;
  readonly revert: () => void;
  readonly publish: (templateId: AdminLayoutTemplateId) => Promise<void>;
}

export function useApplicationLayout(
  applicationCode: string | null,
  instanceId: string | null,
  saasUrl: string,
  fetchImpl?: typeof fetch
): ApplicationLayoutState {
  const scopeId = applicationCode ? layoutTemplateScopeId(applicationCode, instanceId) : null;
  const [template, setTemplate] = useState<AdminLayoutTemplate>(() => layoutTemplateById("classic-sidebar"));
  const [draftId, setDraftId] = useState<AdminLayoutTemplateId | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const stored = useRef<StoredLayoutTemplate | null>(null);
  const request = useRef(0);
  const draftTouched = useRef(false);
  const active = layoutTemplateById(draftId ?? template.id);

  useEffect(() => {
    draftTouched.current = false;
    setDraftId(null);
    if (!scopeId || !saasUrl.trim()) {
      setTemplate(layoutTemplateById("classic-sidebar"));
      return;
    }
    const token = ++request.current;
    const client = createLayoutTemplateClient(saasUrl, fetchImpl);
    let cancelled = false;
    void client.load(scopeId).then((result) => {
      if (cancelled || token !== request.current) return;
      if (result.status === "ready") {
        stored.current = result.stored;
        setTemplate(layoutTemplateById(result.stored.templateId));
        if (!draftTouched.current) setDraftId(null);
        setMessage(null);
        return;
      }
      if (result.status === "unavailable") {
        setMessage(result.message);
        return;
      }
      stored.current = null;
      setTemplate(layoutTemplateById("classic-sidebar"));
      if (!draftTouched.current) setDraftId(null);
      setMessage(result.status === "invalid" ? "The stored layout template was not usable." : null);
    });
    return () => {
      cancelled = true;
    };
  }, [scopeId, saasUrl, fetchImpl]);

  function setDraft(templateId: AdminLayoutTemplateId) {
    draftTouched.current = true;
    setDraftId(layoutTemplateById(templateId).id);
    setMessage(null);
  }

  function revert() {
    draftTouched.current = false;
    setDraftId(null);
    setMessage(null);
  }

  async function publish(templateId: AdminLayoutTemplateId) {
    if (!scopeId || !saasUrl.trim()) {
      setMessage("Layout publishing needs the SaaS Management API.");
      return;
    }
    const token = ++request.current;
    const next = layoutTemplateById(templateId);
    try {
      const saved = await createLayoutTemplateClient(saasUrl, fetchImpl).save(scopeId, next.id, stored.current);
      if (token !== request.current) return;
      stored.current = saved;
      draftTouched.current = false;
      setDraftId(null);
      setTemplate(next);
      setMessage(null);
    } catch {
      setMessage("The layout template was not published.");
    }
  }

  return { template, active, scopeId, message, setDraft, revert, publish };
}
