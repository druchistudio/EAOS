# DruChi Studio — Full-Width Workspace Layout

**Document type:** Proposed implementation task brief  
**Status:** Proposed — not yet registered or authorized  
**Target product:** DruChi Studio  
**Suggested task area:** UI  
**Task ID:** Not assigned. Do not invent or reuse an ID.

---

## 1. Objective

Update the DruChi Studio application shell and page-content layout so that the interface uses the full available viewport width instead of being constrained by a global `1440px` maximum width.

The workspace should maximize usable screen area while maintaining consistent 12px outer content padding.

This is a focused layout correction, not a general redesign.

## 2. User requirement

> Don't restrict app shell => content => max-width to 1440px, make use of full width and padding to 12px 12px 12px. try to use maximum area for UI

Implementation interpretation:
- Remove the global 1440px maximum-width constraint from the application shell/content path.
- Use the full width available to the application.
- Apply 12px padding on the top, right, bottom and left of the main content area.
- Avoid reintroducing the same global width cap through nested page containers.
- Preserve component-specific sizing where it is intentional and useful.

## 3. Scope

### 3.1 Application shell
- Inspect the complete shell-to-content layout chain.
- Remove any global `max-width: 1440px` or equivalent constraint that limits the application workspace.
- Ensure the shell and primary content region can expand to the available viewport width.
- Preserve existing navigation, header, sidebar and panel behavior.
- Ensure flex/grid children can shrink and expand correctly; prevent accidental overflow caused by missing `min-width: 0` or equivalent layout rules where relevant.

### 3.2 Main content container
- Set the main content area's outer padding to 12px on all four sides.
- Use existing styling conventions and design tokens where applicable.
- Ensure page-level wrappers do not impose another global maximum width.
- Keep child-component spacing governed by existing rules; do not globally replace all component spacing with 12px.

### 3.3 Workspace components

Verify representative existing screens/components, especially:
- Data tables and list views.
- Forms and detail views.
- Dashboards and cards.
- Configuration screens.
- Visual editors or canvas-like workspaces, if present.

Do not force every child component to stretch. Components may retain intentional local widths, minimum widths, or readable text measures.

### 3.4 Responsive behavior
- Preserve existing responsive breakpoints and navigation behavior.
- At narrower viewport widths, prevent unintended horizontal page overflow.
- Where a data table legitimately needs horizontal scrolling, keep it inside the table region rather than on the entire application page.
- Verify sidebar/content interactions at supported viewport sizes.

## 4. Explicitly out of scope
- Navigation redesign.
- New UI components or component-library migration.
- Theme Designer behavior or persistence changes.
- AppConfiguration API or persistence changes.
- Backend, database, authentication or authorization changes.
- Redesign of individual screens.
- Global typography, color, density or design-token changes.
- Arbitrary changes to every card, form or component width.

## 5. Constraints and implementation rules
1. Follow the active workspace's implementation governance and approved directory structure.
2. Do not create a second application, workspace, frontend, or source tree.
3. Do not assume that a DruChi Studio frontend exists in the current workspace. Inspect the actual repository.
4. Do not copy code from an archived or separate workspace into the current workspace.
5. Do not change approved architecture or technology decisions.
6. Use the frontend framework and styling system already approved for the actual target repository.
7. Do not add a new dependency for this layout correction unless an existing approved requirement makes it unavoidable.
8. Keep the change minimal and localized to the shell/content layout.
9. Do not claim a screen was verified unless it was actually run and inspected.

## 6. Expected inspection before implementation

Once this task is formally registered and authorized in the correct workspace, inspect:
- The application entry point and root layout.
- The shell component and its content slot/container.
- Global CSS and layout tokens.
- Any shared page/container component that applies maximum width.
- Existing responsive rules.
- Existing tests and browser verification tools.

Identify every constraint in the actual shell → content → page-wrapper chain. Do not perform a blind global search-and-replace of all `max-width` declarations: component-level limits may be intentional.

## 7. Acceptance criteria

| ID | Acceptance criterion |
|---|---|
| LAYOUT-01 | The application shell is no longer globally capped at 1440px. |
| LAYOUT-02 | The main content region uses the full available width of its parent/viewport. |
| LAYOUT-03 | Main content outer padding is 12px on all four sides. |
| LAYOUT-04 | No nested global page wrapper reintroduces an unintended 1440px cap. |
| LAYOUT-05 | Existing navigation, header, sidebar and panel behavior remains functional. |
| LAYOUT-06 | Representative data-heavy screens use the additional horizontal space. |
| LAYOUT-07 | Narrow viewport layouts do not introduce unintended page-level horizontal overflow. |
| LAYOUT-08 | Any required table overflow is contained within the table region. |
| LAYOUT-09 | Existing theme and screen behavior remains unchanged. |
| LAYOUT-10 | Relevant frontend tests pass. |
| LAYOUT-11 | Frontend typecheck and production build pass, if those scripts exist in the target repository. |
| LAYOUT-12 | Before/after screenshots or equivalent browser evidence are recorded at desktop and narrow viewport sizes. |

If a criterion cannot be verified because the relevant application or tooling does not exist, record it as not verified; do not mark it passed.

## 8. Verification plan

Use the actual scripts discovered in the repository. Do not assume package names or commands.

At minimum:
1. Run relevant focused layout/component tests.
2. Run frontend typecheck, if configured.
3. Run the production build, if configured.
4. Launch the application, if the workspace is runnable.
5. Inspect a wide desktop viewport and a narrower supported viewport.
6. Check for unintended document-level horizontal overflow.
7. Inspect representative data-heavy and form-based screens.
8. Record exact commands, exit codes, screenshots/evidence locations and any failures.

Suggested manual viewport checks (adapt to supported breakpoints):
- Wide desktop: 1920 × 1080.
- Standard laptop: 1366 × 768.
- Narrow viewport: 768px wide, or the project's supported tablet breakpoint.

These are verification targets, not a requirement to add new breakpoints.

## 9. Expected implementation report

The completion report must include:
- Task ID and final status.
- Exact files created, modified or deleted.
- Previous and new shell/content layout behavior.
- The source of each removed global width constraint.
- Any intentionally retained component-specific `max-width` rules and why.
- Tests, typecheck and build commands with actual results.
- Browser viewport sizes checked.
- Evidence for horizontal overflow and 12px padding verification.
- Before/after screenshots or their exact repository evidence paths.
- Deviations, unresolved issues and follow-up work.

## 10. Governance dependency — do not skip

The current `EAOS.Next/docs/implementation/CURRENT-STATE.md` and `IMPLEMENTATION-ROADMAP.md` must be checked before this proposal becomes an executable task.

The workspace records currently state:
- `EAOS-WS-001` is complete.
- No other task ID has been issued.
- The workspace contains no application project, solution or frontend package.
- Core Foundation is the next work item awaiting a future instruction and formal task specification.

Therefore:
- This brief is a proposed future DruChi Studio UI task.
- It is not permission to create the DruChi Studio application or bypass Core Foundation.
- Do not assign an ID until the correct workspace's task register and task-area convention have been checked.
- Do not implement this proposal in an unrelated or archived workspace.
- Once the actual DruChi Studio frontend exists in the authorized workspace, register this as a separate bounded task with its own specification and completion record.

---

# Appendix A — Cursor Prompt

Use the following prompt only after the owner confirms the target repository/workspace and the task is formally registered and activated there.

```text
You are working on the DruChi Studio Full-Width Workspace Layout task.

FIRST: VERIFY AUTHORIZATION AND REPOSITORY IDENTITY.

1. Read the repository's implementation governance.
2. Read CURRENT-STATE.md, IMPLEMENTATION-REGISTER.md and IMPLEMENTATION-ROADMAP.md.
3. Confirm the active task ID and status.
4. Read the active task specification.
5. Confirm that the active task is the DruChi Studio Full-Width Workspace Layout task and that this repository actually contains the DruChi Studio frontend.
6. Inspect the root README and approved architecture/engineering standards.

If there is no active registered task for this work, if the current state identifies another active task, or if this workspace does not contain the DruChi Studio frontend:
- STOP.
- Do not create or modify application code.
- Do not create a new frontend, package, project, solution, source root or alternate workspace.
- Do not copy code from another or archived repository.
- Report the exact governance/repository evidence and the next authorized step.

IMPLEMENTATION BOUNDARY

Once authorization is confirmed, implement only the registered Full-Width Workspace Layout specification.

User requirement:
- Remove the global 1440px max-width restriction from the DruChi Studio app-shell-to-content layout.
- Use the full available viewport width.
- Apply 12px outer padding on all four sides of the main content area.
- Maximize usable workspace area.
- Do not globally stretch every child component; preserve intentional component-specific sizing.

INSPECTION BEFORE EDITING

Inspect the actual:
- Application root and shell.
- Header/sidebar/content layout.
- Main content wrapper and page-level containers.
- Global CSS and design tokens.
- Responsive breakpoints.
- Shared layout components.
- Existing tests and browser verification setup.

Trace the complete shell -> content -> page-wrapper chain. Find the actual source of the 1440px restriction. Do not blindly remove all max-width declarations; local component constraints may be intentional.

Before editing, report:
- The exact files that impose the global width cap.
- The proposed minimal file-change list.
- Any conflict with the active specification.
Then proceed only if the implementation is within the registered task.

IMPLEMENTATION REQUIREMENTS

1. Remove only unintended global 1440px constraints on the shell/content path.
2. Make the shell and primary content region use available width.
3. Set main content outer padding to 12px on all four sides.
4. Remove nested page-wrapper caps only where they duplicate the global restriction.
5. Preserve existing navigation, header, sidebar, theme and component behavior.
6. Preserve intentional local component widths.
7. Prevent flex/grid overflow using the existing layout conventions.
8. Keep legitimate table horizontal scrolling contained within the table region.
9. Preserve responsive breakpoints; do not invent a new responsive design system.
10. Do not modify backend, API, database, authentication, AppConfiguration or Theme Designer persistence.
11. Do not add dependencies unless explicitly required by the registered specification.
12. Do not restructure the project or create alternate layout systems.

VERIFICATION

Run the actual repository scripts discovered during inspection:
- Focused tests.
- Typecheck.
- Production build.

If the application can be run, inspect:
- Wide desktop (approximately 1920x1080).
- Standard laptop (approximately 1366x768).
- Narrow supported viewport (approximately 768px wide).

Verify:
- Main content spans the available width.
- Main content has 12px outer padding on all four sides.
- No unintended 1440px cap remains in the shell/content chain.
- No unintended page-level horizontal overflow.
- Tables contain their own horizontal scrolling when necessary.
- Navigation and existing screens still work.
- Theme behavior remains unchanged.

Do not report a test, build, browser check or screenshot as passed unless you actually executed it and observed the result.

DOCUMENTATION AND HANDOFF

Follow the repository's governance exactly. Update the registered task's completion record, implementation register, CURRENT-STATE.md and CHANGELOG.md as required.

The completion record must contain:
- Exact files changed.
- Layout constraints found and removed.
- Intentional max-width constraints retained and rationale.
- Commands executed and exact results.
- Browser viewport checks and evidence.
- Screenshots/evidence paths.
- Deviations and unresolved issues.
- Final status: Complete only if acceptance criteria are verified; otherwise Blocked or In Progress as appropriate.

Do not modify unrelated documentation or create duplicate task records.

At the end, provide a concise execution report with the task ID, changed files, test/build results, visual verification evidence and outstanding issues.
```
