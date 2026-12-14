import type { PresentationPlatform } from "../presentation/model";
import type { ResolvedEntityPresentation } from "../presentation/resolve";

export interface ContainerOpenResult {
  reused: boolean;
  available: boolean;
  fallback: "none" | "in-app";
  reason?: string;
}

export interface WorkspaceContainerAdapter {
  readonly platform: PresentationPlatform;
  readonly nativeWindowCount: number;
  open(request: { targetName: string; url: string; window: ResolvedEntityPresentation }): Promise<ContainerOpenResult>;
  focus(targetName: string): Promise<boolean>;
  applyWindow(targetName: string, window: ResolvedEntityPresentation): Promise<void>;
  close(targetName: string): Promise<void>;
}

export interface WebTabHandle {
  targetName: string;
  closed: boolean;
}

export interface WebTabPort {
  open(targetName: string, url: string): { blocked: true } | { blocked: false; handle: WebTabHandle };
  focus(targetName: string): boolean;
  isClosed(targetName: string): boolean;
}

export class WebWorkspaceAdapter implements WorkspaceContainerAdapter {
  readonly platform = "web" as const;
  nativeWindowCount = 0;
  lastLayout: ResolvedEntityPresentation["layout"] | null = null;
  browserResizeAttempts = 0;
  private opened = false;

  constructor(private readonly port: WebTabPort) {}

  async open(request: { targetName: string; url: string; window: ResolvedEntityPresentation }): Promise<ContainerOpenResult> {
    this.applyLayout(request.window);
    const result = this.port.open(request.targetName, request.url);
    if (result.blocked) return { reused: false, available: false, fallback: "in-app", reason: "popup-blocked" };
    const reused = this.opened;
    this.opened = true;
    return { reused, available: true, fallback: "none" };
  }

  async focus(targetName: string): Promise<boolean> {
    if (this.port.isClosed(targetName)) return false;
    return this.port.focus(targetName);
  }

  async applyWindow(_targetName: string, window: ResolvedEntityPresentation): Promise<void> {
    this.applyLayout(window);
  }

  async close(): Promise<void> {
    this.opened = false;
  }

  private applyLayout(window: ResolvedEntityPresentation): void {
    this.lastLayout = window.layout;
    this.browserResizeAttempts += 0;
  }
}

export function createBrowserWebTabPort(openImpl: (url: string, target: string) => Window | null): WebTabPort {
  const tabs = new Map<string, Window>();
  return {
    open(targetName, url) {
      const existing = tabs.get(targetName);
      if (existing && !existing.closed) {
        existing.focus();
        return { blocked: false, handle: { targetName, closed: false } };
      }
      const opened = openImpl(url, targetName);
      if (!opened) return { blocked: true };
      tabs.set(targetName, opened);
      return { blocked: false, handle: { targetName, closed: false } };
    },
    focus(targetName) {
      const existing = tabs.get(targetName);
      if (!existing || existing.closed) return false;
      existing.focus();
      return true;
    },
    isClosed(targetName) {
      const existing = tabs.get(targetName);
      return !existing || existing.closed;
    }
  };
}

export interface DesktopWindowRecord {
  label: string;
  focused: boolean;
  maximized: boolean;
  x: number;
  y: number;
  width: number;
  height: number;
  minWidth: number;
  minHeight: number;
  resizable: boolean;
  closed: boolean;
}

export interface DesktopWindowPort {
  find(label: string): DesktopWindowRecord | null;
  create(record: DesktopWindowRecord): DesktopWindowRecord;
  focus(label: string): void;
  apply(label: string, patch: Partial<DesktopWindowRecord>): void;
  requestClose(label: string): void;
}

export class InMemoryDesktopWindowPort implements DesktopWindowPort {
  readonly windows = new Map<string, DesktopWindowRecord>();

  find(label: string): DesktopWindowRecord | null {
    const found = this.windows.get(label);
    return found && !found.closed ? found : null;
  }

  create(record: DesktopWindowRecord): DesktopWindowRecord {
    const existing = this.find(record.label);
    if (existing) {
      existing.focused = true;
      return existing;
    }
    this.windows.set(record.label, record);
    return record;
  }

  focus(label: string): void {
    const found = this.find(label);
    if (found) found.focused = true;
  }

  apply(label: string, patch: Partial<DesktopWindowRecord>): void {
    const found = this.find(label);
    if (!found) return;
    Object.assign(found, patch);
  }

  requestClose(label: string): void {
    const found = this.find(label);
    if (found) found.closed = true;
  }
}

export interface TauriWindowBinding {
  label: string;
  focus(): Promise<void>;
  setSize(width: number, height: number): Promise<void>;
  setMinSize(width: number, height: number): Promise<void>;
  setPosition(x: number, y: number): Promise<void>;
  maximize(): Promise<void>;
  unmaximize(): Promise<void>;
  close(): Promise<void>;
}

export interface TauriWindowApi {
  getByLabel(label: string): Promise<TauriWindowBinding | null>;
  create(record: DesktopWindowRecord): Promise<TauriWindowBinding>;
}

export function createTauriDesktopPort(api: TauriWindowApi): DesktopWindowPort {
  const cache = new Map<string, DesktopWindowRecord>();
  return {
    find(label) {
      return cache.get(label) ?? null;
    },
    create(record) {
      const existing = cache.get(record.label);
      if (existing && !existing.closed) {
        existing.focused = true;
        return existing;
      }
      cache.set(record.label, record);
      void api.getByLabel(record.label).then((found) => {
        if (!found) void api.create(record);
        else void found.focus();
      });
      return record;
    },
    focus(label) {
      const found = cache.get(label);
      if (found) found.focused = true;
      void api.getByLabel(label).then((window) => window?.focus());
    },
    apply(label, patch) {
      const found = cache.get(label);
      if (found) Object.assign(found, patch);
      void api.getByLabel(label).then((window) => {
        if (!window) return;
        if (patch.maximized) void window.maximize();
        else if (patch.maximized === false) void window.unmaximize();
        if (patch.width && patch.height) void window.setSize(patch.width, patch.height);
        if (patch.minWidth && patch.minHeight) void window.setMinSize(patch.minWidth, patch.minHeight);
        if (patch.x !== undefined && patch.y !== undefined) void window.setPosition(patch.x, patch.y);
      });
    },
    requestClose(label) {
      const found = cache.get(label);
      if (found) found.closed = true;
      void api.getByLabel(label).then((window) => window?.close());
    }
  };
}

export class DesktopWorkspaceAdapter implements WorkspaceContainerAdapter {
  readonly platform = "desktop" as const;
  nativeWindowCount = 0;

  constructor(
    private readonly port: DesktopWindowPort,
    private readonly unavailable = false
  ) {}

  async open(request: { targetName: string; url: string; window: ResolvedEntityPresentation }): Promise<ContainerOpenResult> {
    if (this.unavailable) return { reused: false, available: false, fallback: "in-app", reason: "desktop_host_unavailable" };
    const existing = this.port.find(request.targetName);
    if (existing) {
      this.port.focus(request.targetName);
      await this.applyWindow(request.targetName, request.window);
      return { reused: true, available: true, fallback: "none" };
    }
    this.port.create({
      label: request.targetName,
      focused: true,
      maximized: request.window.maximized,
      x: request.window.x,
      y: request.window.y,
      width: request.window.width,
      height: request.window.height,
      minWidth: request.window.minWidth,
      minHeight: request.window.minHeight,
      resizable: request.window.resizable,
      closed: false
    });
    this.nativeWindowCount = 1;
    return { reused: false, available: true, fallback: "none" };
  }

  async focus(targetName: string): Promise<boolean> {
    if (!this.port.find(targetName)) return false;
    this.port.focus(targetName);
    return true;
  }

  async applyWindow(targetName: string, window: ResolvedEntityPresentation): Promise<void> {
    this.port.apply(targetName, {
      maximized: window.maximized,
      width: window.width,
      height: window.height,
      minWidth: window.minWidth,
      minHeight: window.minHeight,
      x: window.x,
      y: window.y,
      resizable: window.resizable
    });
    this.nativeWindowCount = this.port.find(targetName) ? 1 : this.nativeWindowCount;
  }

  async close(targetName: string): Promise<void> {
    this.port.requestClose(targetName);
    this.nativeWindowCount = 0;
  }
}

export class MobileWorkspaceAdapter implements WorkspaceContainerAdapter {
  readonly platform = "mobile" as const;
  nativeWindowCount = 0;
  readonly stack: string[] = [];
  route: string | null = null;

  constructor(private readonly navigate: (route: string) => void) {}

  async open(request: { targetName: string; url: string }): Promise<ContainerOpenResult> {
    const reused = this.route !== null;
    if (!reused) {
      this.route = request.url;
      this.navigate(request.url);
    }
    return { reused, available: true, fallback: "none" };
  }

  async focus(): Promise<boolean> {
    return true;
  }

  async applyWindow(): Promise<void> {
    this.nativeWindowCount = 0;
  }

  async close(): Promise<void> {
    this.stack.length = 0;
    this.route = null;
  }

  push(formInstanceId: string): void {
    this.stack.push(formInstanceId);
  }

  pop(): string | undefined {
    return this.stack.pop();
  }
}

export class InAppWorkspaceAdapter implements WorkspaceContainerAdapter {
  readonly platform = "web" as const;
  nativeWindowCount = 0;
  opens = 0;

  async open(): Promise<ContainerOpenResult> {
    this.opens += 1;
    return { reused: this.opens > 1, available: true, fallback: "none" };
  }

  async focus(): Promise<boolean> {
    return true;
  }

  async applyWindow(): Promise<void> {}

  async close(): Promise<void> {
    this.opens = 0;
  }
}

export function detectPlatform(hints: { tauri?: boolean; capacitor?: boolean } = {}): PresentationPlatform {
  if (hints.tauri) return "desktop";
  if (hints.capacitor) return "mobile";
  if (typeof window !== "undefined" && "__TAURI_INTERNALS__" in window) return "desktop";
  if (typeof window !== "undefined" && "Capacitor" in window) return "mobile";
  return "web";
}
