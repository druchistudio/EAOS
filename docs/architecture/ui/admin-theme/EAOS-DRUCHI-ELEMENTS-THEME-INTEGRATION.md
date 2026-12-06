# DruChi Elements theme integration

Button, from Stage 2 Increment 2, consumes semantic color variables and the `button-text` role. Its public API is unchanged. Size still changes min height and padding only. The Theme Builder preview places that Button and Input inside ThemeProvider with the draft appearance, so the preview can show the draft palette.

The running Admin Shell does not receive the draft appearance. Top bar, sidebar, info panel, footer, page headers, DataTable, and the other exported elements were not switched onto the Theme Definition in this assignment. The compliance matrix is therefore unchanged: Button remains Partial, and no element was marked Compliant because a preview consumed a token.

Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip remain deferred. Density, elevation, and motion values are stored on the profile and shown in the draft preview. They are not a new shell geometry system.
