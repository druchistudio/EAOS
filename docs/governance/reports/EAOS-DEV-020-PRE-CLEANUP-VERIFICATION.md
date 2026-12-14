# EAOS-DEV-020 pre-cleanup verification

Read-only check before any database was dropped. No catalog was created, altered, or deleted for this report. `SaaSManagementDB` was not rebuilt. The four customer databases were not modified.

Checked on 2026-12-10 against `localhost\SQLEXPRESS2019`. The development integrated-security connection was used. The connection string is not recorded here.

## Protected databases — present and online

| Database | Created (server local) | State |
|---|---|---|
| `SaaSManagementDB` | 2026-12-10 07:37:57 | ONLINE |
| `EAOS_commerce_tenant1de32389_commerce186bd46b` | 2026-12-10 07:40:16 | ONLINE |
| `EAOS_commerce_tenantdadac49d_commerce91a04eb2` | 2026-12-10 07:40:20 | ONLINE |
| `EAOS_academy_tenant81c77fcd_academyf7b20fe0` | 2026-12-10 07:40:24 | ONLINE |
| `EAOS_academy_tenant7714ec69_academyebdfaafd` | 2026-12-10 07:41:51 | ONLINE |

`SaaSManagementDB.control.Instance` had exactly these four rows, all `Completed` / `ready`:

| Instance | Tenant | Application | Database |
|---|---|---|---|
| `commerce-186bd46b` | `tenant-1de32389` | commerce | `EAOS_commerce_tenant1de32389_commerce186bd46b` |
| `commerce-91a04eb2` | `tenant-dadac49d` | commerce | `EAOS_commerce_tenantdadac49d_commerce91a04eb2` |
| `academy-f7b20fe0` | `tenant-81c77fcd` | academy | `EAOS_academy_tenant81c77fcd_academyf7b20fe0` |
| `academy-ebdfaafd` | `tenant-7714ec69` | academy | `EAOS_academy_tenant7714ec69_academyebdfaafd` |

Tenants: Dev Commerce Silver, Dev Commerce Gold, Dev Academy Basic, Dev Academy Intermediate, all `active`.

## Abandoned EAOSIT databases approved for this cleanup

All 13 names from `docs/governance/reports/EAOS-DATABASE-INVENTORY-INVESTIGATION.md` were still present and `ONLINE`. Each name matches the host-test convention `EAOSIT` plus eight hex characters, then either `Control` or `_{commerce|academy}_tenant{8hex}_{commerce|academy}{8hex}`. None is `SaaSManagementDB` or an `EAOS_commerce_` / `EAOS_academy_` customer database. None is referenced by `SaaSManagementDB.control.Instance`.

| Database | Created (server local) |
|---|---|
| `EAOSITcf6cee10Control` | 2026-12-10 11:34:51 |
| `EAOSIT69dfd0e6_commerce_tenant9af5a2d3_commerce9077e492` | 2026-12-10 11:35:14 |
| `EAOSIT0b7a8a10_commerce_tenant71e9c8b2_commercec56169e3` | 2026-12-10 11:35:15 |
| `EAOSITabdc3f38_commerce_tenantb027a354_commerce4fa66c1f` | 2026-12-10 11:35:16 |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce11918418` | 2026-12-10 11:35:21 |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commerce584c362d` | 2026-12-10 11:35:34 |
| `EAOSITd7db3977_commerce_tenant45fe7ac2_commerce78a78db5` | 2026-12-10 11:35:38 |
| `EAOSIT69dfd0e6_academy_tenant53cc8607_academye0c83cdb` | 2026-12-10 11:35:41 |
| `EAOSITabdc3f38_commerce_tenantb027a354_commercea1f4f028` | 2026-12-10 11:35:42 |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce53810537` | 2026-12-10 11:35:44 |
| `EAOSITf71adecc_commerce_tenant205c3235_commerce82226a05` | 2026-12-10 11:35:51 |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commercec0e93fe5` | 2026-12-10 11:35:57 |
| `EAOSITdcf62eba_commerce_tenant3215f94f_commerce6ab39ddb` | 2026-12-10 11:36:01 |

## Active use

`sys.dm_exec_sessions` showed one session on an EAOS-family database: SQL Server Management Studio connected to `SaaSManagementDB`. No session was connected to any `EAOSIT*` database or to either customer database. No `testhost` or `vstest.console` process was running.

## DEV002 databases

`SaaSManagementDB_DEV002_ApiTests` and `SaaSManagementDB_DEV002_PersistenceTests` were not on the server (`DB_ID` returned null for both). There is nothing to drop. Their fixtures still leave a database behind when the suites run, and that lifecycle is corrected in this task so the next run removes the database it creates.

## Decision

All 13 `EAOSIT*` databases passed the name, ownership, abandonment, and idle checks. They are the cleanup set. The five protected databases are excluded from every drop statement.
