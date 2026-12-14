# EAOS-IMPLEMENTATION-020 — Result

Completed 11 December 2026. Admin design-system completion on `feature/EAOS-PRODUCT-001` at HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. Nothing was committed or pushed. No database migration was added and no SQL integration test was run.

`EAOS-IMPLEMENTATION-017` was not used. The official register's last application row was `EAOS-IMPLEMENTATION-012-A`. Result documents already exist for 018 and 019. Identifiers 011–014 appear only as unregistered proposals. 015–017 do not appear. 020 is the next unused identifier.

## Scope

- Danger action background `#dc2626`, foreground `#ffffff`.
- Four layout templates rendered by the existing Admin Shell.
- Published template stored as AppConfiguration key `admin.layout.template`.
- Studio draft preview separated from the published value.
- Commerce and Academy resolve a scope id per instance.
- Studio overview actions and structured Studio tables use the shared Button and DataTable.

## Danger contrast

White `#ffffff` on `#dc2626` measures **4.829:1**. Black on the same red measures 4.348:1, so the status foreground is white. Success `#117335` remains 5.953:1 with white. Primary `#2563eb` remains 5.169:1 with white. Warning and info tokens were not changed.

The live Studio theme root exposed `--color-danger: #dc2626` and `--color-danger-foreground: #ffffff`. A probe button computed `rgb(220, 38, 38)` and `rgb(255, 255, 255)`.

## Layout runtime

One registry remains in `src/shared/frontend/ui/src/layout-templates.ts`. Unknown and non-Active values resolve to Classic Sidebar. Studio Settings keeps the dropdown as a draft and shows a preview. Publish layout writes Feature-scoped AppConfiguration and then applies it to the shell. Commerce and Academy use `useApplicationLayout` on the existing application shell. A Commerce instance published as Compact Sidebar stayed Compact; an Academy instance loaded from the same response stayed Workspace Layout.

## Browser measurements

Studio at `http://127.0.0.1:5173/`, light appearance, template `classic-sidebar`:

| Viewport | Top bar | Footer | Sidebar | Document scroll |
| --- | ---: | ---: | --- | --- |
| 1372×635 desktop | 48×1372 | 28×1372 | 264 when expanded, 76 when collapsed | no |
| 768×1024 tablet | 48×768 | 28×768 | absolute drawer, 264 wide | no |
| 390×844 mobile | 48×390 | 28×390 | drawer | no |

Setting the shell attribute without saving showed Horizontal Navigation as a column and Workspace Layout as a 76px sidebar. Open Theme Designer computed `rgb(37, 99, 235)` with white text and a 6px radius.

Commerce at `http://127.0.0.1:5174/applications/commerce/instances/dev-commerce-north` rendered the shared shell as `classic-sidebar`, navigation 264×607, top bar 48, footer 28, no document scroll. The development context request failed with `Failed to construct 'URL': Invalid base URL`, so the instance layout form was not reached in the browser. The isolation test covers that path. SMP at `http://127.0.0.1:5178/` is the sign-in gate. After sign-in it uses the Studio shell with scope `smp`.

## Tests

- `@eaos/druchi-studio`: 51 files, 370 tests passed. `tsc --noEmit` passed. Production build passed.
- `@eaos/application`: 15 files, 58 tests passed. `tsc --noEmit` passed. Production build passed.
- SQL integration tests were not run.

## Limitations

- There is no pixel-diff tool in the repository. Coverage is rendered DOM, CSS, and browser measurements.
- The Theme Designer sample orders table remains a color preview, not a data grid.
- The live Commerce context error above was not changed in this task.
- Historical reports still name the previous danger red `#fb0404`.
