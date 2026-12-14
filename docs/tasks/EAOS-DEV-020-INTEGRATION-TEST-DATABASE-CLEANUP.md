# EAOS-DEV-020 — Integration test database cleanup

Status: **Implemented — Verified**

## Outcome

The 13 abandoned `EAOSIT*` databases named in `docs/governance/reports/EAOS-DATABASE-INVENTORY-INVESTIGATION.md` were dropped after individual verification. `SaaSManagementDB` and the four customer databases were not modified. SMP still has the same four completed application instances.

Host tests now use one control-plane clone per test process. Schema creation for that clone is serialized, and the recovery-token index creation tolerates the duplicate-index error that previously crashed a parallel run. Each test run owns its tenant databases and drops only those names. A separate stale-cleanup command can identify leftovers from a dead test process. It does not run when the application host starts.

## Reports

- `docs/governance/reports/EAOS-DEV-020-PRE-CLEANUP-VERIFICATION.md`
- `docs/governance/reports/EAOS-DEV-020-CLEANUP-RESULT.md`
- `docs/governance/reports/EAOS-DEV-020-TEST-ISOLATION-RESULT.md`

Nothing in this task was committed or pushed.
