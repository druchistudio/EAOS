import React, { useState, type ReactNode, type RefObject } from "react";
import { Button } from "./button";

export interface AdminShellBranding {
  readonly mark: string;
  readonly title: string;
  readonly subtitle?: string;
}

export interface AdminShellCrumb {
  readonly label: string;
  readonly href?: string;
}

export interface AdminShellWorkspaceOption {
  readonly mark: string;
  readonly title: string;
  readonly subtitle?: string;
}

export interface AdminShellProfile {
  readonly initials: string;
  readonly name: string;
  readonly role?: string;
}

export interface AdminFooterItem {
  readonly id: string;
  readonly section: "left" | "middle" | "right";
  readonly label: string;
}

function Icon({ children }: { children: ReactNode }) {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      {children}
    </svg>
  );
}

function PanelLeftIcon() {
  return <Icon><rect x="3" y="3" width="18" height="18" rx="2" /><path d="M9 3v18" /></Icon>;
}

function PanelLeftCloseIcon() {
  return <Icon><rect x="3" y="3" width="18" height="18" rx="2" /><path d="M9 3v18M14 9l-3 3 3 3" /></Icon>;
}

function PanelRightIcon() {
  return <Icon><rect x="3" y="3" width="18" height="18" rx="2" /><path d="M15 3v18" /></Icon>;
}

function SearchIcon() {
  return <Icon><circle cx="11" cy="11" r="7" /><path d="M20 20l-3.5-3.5" /></Icon>;
}

function BellIcon() {
  return <Icon><path d="M6 8a6 6 0 0 1 12 0c0 7 3 7 3 7H3s3 0 3-7" /><path d="M10 19a2 2 0 0 0 4 0" /></Icon>;
}

function HelpIcon() {
  return <Icon><circle cx="12" cy="12" r="9" /><path d="M9.5 9a2.5 2.5 0 1 1 3.5 2.3c-.7.4-1 1-1 1.7" /><path d="M12 17h.01" /></Icon>;
}

function CloseIcon() {
  return <Icon><path d="M6 6l12 12M18 6L6 18" /></Icon>;
}

function PinIcon() {
  return <Icon><path d="M9 4h6l-1 6 3 2v2H7v-2l3-2L9 4zM12 14v6" /></Icon>;
}

function InfoMarkIcon() {
  return <Icon><circle cx="12" cy="12" r="9" /><path d="M12 11v6M12 8h.01" /></Icon>;
}

function ChevronIcon() {
  return (
    <svg width="15" height="15" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M6 9l6 6 6-6" />
    </svg>
  );
}

function MoreIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="currentColor">
      <circle cx="6" cy="12" r="1.6" />
      <circle cx="12" cy="12" r="1.6" />
      <circle cx="18" cy="12" r="1.6" />
    </svg>
  );
}

export function AdminTopbar({
  breadcrumbs,
  searchLabel = "Search anything",
  searchShortcut = "Ctrl K",
  onSearch,
  notificationLabel = "Notifications",
  onNotifications,
  showPanel = true,
  infoOpen = false,
  onToggleInfo,
  infoToggleRef,
  collapsed = false,
  compact = false,
  navOpen = false,
  onToggleNavigation,
  helpLabel = "Help",
  onHelp,
  onSignOut,
  profile,
  contextTitle,
  contextCrumbs = [],
  onContextNavigate
}: {
  breadcrumbs: readonly AdminShellCrumb[];
  searchLabel?: string;
  searchShortcut?: string;
  onSearch?: () => void;
  notificationLabel?: string;
  onNotifications?: () => void;
  showPanel?: boolean;
  infoOpen?: boolean;
  onToggleInfo?: () => void;
  infoToggleRef?: RefObject<HTMLButtonElement | null>;
  collapsed?: boolean;
  compact?: boolean;
  navOpen?: boolean;
  onToggleNavigation?: () => void;
  helpLabel?: string;
  onHelp?: () => void;
  onSignOut?: () => void;
  profile?: AdminShellProfile;
  contextTitle?: string;
  contextCrumbs?: readonly AdminShellCrumb[];
  onContextNavigate?: (href: string) => void;
}) {
  const [accountOpen, setAccountOpen] = useState(false);
  const [moreOpen, setMoreOpen] = useState(false);
  const navigationLabel = compact ? (navOpen ? "Close navigation" : "Open navigation") : collapsed ? "Expand navigation" : "Collapse navigation";
  const navigationExpanded = compact ? navOpen : !collapsed;
  const applicationTitle = breadcrumbs[0]?.label ?? "";
  function closeAccount() {
    setAccountOpen(false);
  }
  const leading = (
    <>
      <button type="button" className="icon-btn" aria-label={navigationLabel} aria-expanded={navigationExpanded} title={navigationLabel} onClick={onToggleNavigation}>
        {collapsed ? <PanelLeftIcon /> : <PanelLeftCloseIcon />}
      </button>
      <div className="breadcrumbs">
        <strong data-typography-role="app-title" className={`app-title${breadcrumbs.length === 1 ? " is-application" : ""}`}>{applicationTitle}</strong>
        {breadcrumbs.slice(1).map((crumb, index) => (
          <span key={`${crumb.label}-${index}`} data-typography-role="breadcrumb-label" className="crumb-rest">
            <b>/</b>
            {crumb.label}
          </span>
        ))}
      </div>
    </>
  );
  return (
    <header className={`topbar admin-topbar${contextTitle ? " has-context" : ""}`} data-region="topbar">
      {contextTitle ? <div className="topbar-lead">{leading}</div> : leading}
      {contextTitle ? <AdminContextBar className="admin-context-inline" title={contextTitle} crumbs={contextCrumbs} onNavigate={onContextNavigate} /> : null}
      <div className={`top-actions${moreOpen ? " is-more-open" : ""}`}>
        <button type="button" className="icon-btn top-more" aria-label="More actions" title="More actions" aria-expanded={moreOpen} aria-haspopup="menu" onClick={() => setMoreOpen((open) => !open)}>
          <MoreIcon />
        </button>
        <div className="top-action-cluster" role="group" aria-label="Shell actions">
          <button type="button" className="icon-btn" title={searchShortcut ? `${searchLabel} (${searchShortcut})` : searchLabel} aria-label={searchLabel} onClick={onSearch}>
            <SearchIcon />
          </button>
          <button type="button" className="icon-btn" aria-label={notificationLabel} title={notificationLabel} onClick={onNotifications}>
            <BellIcon />
          </button>
          <button type="button" className="icon-btn" aria-label={helpLabel} title={helpLabel} onClick={onHelp}>
            <HelpIcon />
          </button>
          {showPanel ? (
            <button
              ref={infoToggleRef}
              type="button"
              className="icon-btn"
              aria-label="Info panel"
              title={infoOpen ? "Hide right panel" : "Show right panel"}
              aria-pressed={infoOpen}
              aria-expanded={infoOpen}
              aria-controls="admin-info-panel"
              onClick={onToggleInfo}
            >
              <PanelRightIcon />
            </button>
          ) : null}
        </div>
        {profile ? (
          <div className="top-account">
            <button
              type="button"
              className="top-account-trigger"
              aria-label="Account menu"
              aria-haspopup="menu"
              aria-expanded={accountOpen}
              onClick={() => setAccountOpen((open) => !open)}
              onKeyDown={(event) => { if (event.key === "Escape") closeAccount(); }}
            >
              <span className="top-avatar">{profile.initials}</span>
              <span className="top-account-name">{profile.name}</span>
              <ChevronIcon />
            </button>
            {accountOpen ? (
              <div
                role="menu"
                aria-label="Account"
                className="top-account-menu"
                onKeyDown={(event) => { if (event.key === "Escape") closeAccount(); }}
              >
                {onSignOut ? (
                  <Button type="button" role="menuitem" variant="ghost" size="sm" onClick={() => { closeAccount(); onSignOut(); }}>Sign out</Button>
                ) : null}
              </div>
            ) : null}
          </div>
        ) : onSignOut ? <Button type="button" variant="outline" size="sm" onClick={onSignOut}>Sign out</Button> : null}
      </div>
    </header>
  );
}

export function AdminContextBar({
  title,
  crumbs,
  onNavigate,
  className = "admin-context"
}: {
  title: string;
  crumbs: readonly AdminShellCrumb[];
  onNavigate?: (href: string) => void;
  className?: string;
}) {
  return (
    <div className={className} data-region={className === "admin-context" ? "context" : undefined}>
      <strong data-typography-role="page-title" className="admin-context-title">{title}</strong>
      {crumbs.length > 0 ? (
        <nav aria-label="Breadcrumb">
          <ol className="admin-context-crumbs">
            {crumbs.map((crumb, index) => {
              const current = index === crumbs.length - 1;
              return (
                <li key={`${crumb.label}-${index}`}>
                  {index > 0 ? <span className="admin-context-sep" aria-hidden="true">&gt;</span> : null}
                  {crumb.href && !current ? (
                    <a
                      href={crumb.href}
                      onClick={(event) => {
                        if (!onNavigate || event.button !== 0 || event.metaKey || event.altKey || event.ctrlKey || event.shiftKey) return;
                        event.preventDefault();
                        onNavigate(crumb.href ?? "");
                      }}
                    >
                      {crumb.label}
                    </a>
                  ) : (
                    <span data-typography-role={current ? "breadcrumb-current" : "breadcrumb-label"} aria-current={current ? "page" : undefined}>{crumb.label}</span>
                  )}
                </li>
              );
            })}
          </ol>
        </nav>
      ) : null}
    </div>
  );
}

export function AdminSidebar({
  branding,
  workspace,
  collapsed = false,
  showLabels = true,
  navigation,
  helpLabel = "Help & Documentation",
  onHelp,
  profile,
  rootRef
}: {
  branding: AdminShellBranding;
  workspace?: AdminShellWorkspaceOption;
  collapsed?: boolean;
  showLabels?: boolean;
  navigation: ReactNode;
  helpLabel?: string;
  onHelp?: () => void;
  profile?: AdminShellProfile;
  rootRef?: RefObject<HTMLElement | null>;
}) {
  return (
    <aside ref={rootRef} className={`sidebar${collapsed ? " collapsed" : ""}`} data-region="sidebar" data-navigation-host="eaos-navigation" aria-label="Application navigation">
      <div className="brand">
        <div className="brand-mark">{branding.mark}</div>
        {showLabels ? (
          <div>
            <strong data-typography-role="app-title">{branding.title}</strong>
            {branding.subtitle ? <span data-typography-role="app-subtitle">{branding.subtitle}</span> : null}
          </div>
        ) : null}
      </div>
      {workspace ? (
        <div className="workspace-switch">
          <div className="workspace-icon">{workspace.mark}</div>
          {showLabels ? (
            <>
              <div className="workspace-copy">
                <strong data-typography-role="section-title">{workspace.title}</strong>
                {workspace.subtitle ? <span data-typography-role="section-description">{workspace.subtitle}</span> : null}
              </div>
              <ChevronIcon />
            </>
          ) : null}
        </div>
      ) : null}
      <div className="sidebar-scroll" data-region="sidebar-scroll" tabIndex={0} aria-label="Workspace navigation">
        {navigation}
      </div>
      <div className="sidebar-bottom">
        <button type="button" aria-label={helpLabel} onClick={onHelp}>
          <HelpIcon />
          {showLabels ? helpLabel : null}
        </button>
        {profile ? (
          <div className="profile">
            <div className="avatar">{profile.initials}</div>
            {showLabels ? (
              <div>
                <strong data-typography-role="body-strong">{profile.name}</strong>
                {profile.role ? <span data-typography-role="body-small">{profile.role}</span> : null}
              </div>
            ) : null}
          </div>
        ) : null}
      </div>
    </aside>
  );
}

export function AdminWorkspace({ children }: { children: ReactNode }) {
  return <div className="content">{children}</div>;
}

export function AdminRightPanel({
  open,
  title = "Info Panel",
  pinned = false,
  onTogglePin,
  onClose,
  closeRef,
  children
}: {
  open: boolean;
  title?: string;
  pinned?: boolean;
  onTogglePin?: () => void;
  onClose?: () => void;
  closeRef?: RefObject<HTMLButtonElement | null>;
  children?: ReactNode;
}) {
  return (
    <aside id="admin-info-panel" className={`admin-info-panel${open ? " is-open" : ""}`} data-region="info-panel" data-pinned={pinned ? "true" : "false"} hidden={!open} aria-labelledby="info-panel-title">
      <div className="info-panel-header">
        <InfoMarkIcon />
        <h2 id="info-panel-title" data-typography-role="section-title">{title}</h2>
        <button
          type="button"
          className="icon-btn info-pin"
          aria-label={pinned ? "Unpin Right Panel" : "Pin Right Panel"}
          aria-pressed={pinned}
          title={pinned ? "Unpin Right Panel" : "Pin Right Panel"}
          onClick={(event) => {
            event.stopPropagation();
            onTogglePin?.();
          }}
        >
          <PinIcon />
        </button>
        <button ref={closeRef} type="button" className="icon-btn" aria-label="Close info panel" title="Close" onClick={onClose}>
          <CloseIcon />
        </button>
      </div>
      {children}
    </aside>
  );
}

export function AdminFooter({ items }: { items: readonly AdminFooterItem[] }) {
  return (
    <footer className="admin-status-bar" data-region="statusbar">
      {(["left", "middle", "right"] as const).map((section) => (
        <div key={section} className={`admin-status-section ${section}`}>
          {items.filter((item) => item.section === section).map((item) => (
            <span key={item.id} data-typography-role="footer-status-text" title={item.label}>{item.label}</span>
          ))}
        </div>
      ))}
    </footer>
  );
}
