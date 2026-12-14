# EAOS-DEV-020 cleanup result

Status: **Implemented — Verified**

The 13 abandoned integration-test databases were dropped one by one. No wildcard delete was used. `SaaSManagementDB` was not rebuilt. The four customer databases and their instance rows were not modified. Nothing was committed or pushed.

## Before

The pre-cleanup read is in `docs/governance/reports/EAOS-DEV-020-PRE-CLEANUP-VERIFICATION.md`. At that read the server had the five protected databases, all online, and these 13 abandoned databases, all online, with no sessions and no `testhost` or `vstest.console` process:

| Database |
|---|
| `EAOSITcf6cee10Control` |
| `EAOSIT69dfd0e6_commerce_tenant9af5a2d3_commerce9077e492` |
| `EAOSIT0b7a8a10_commerce_tenant71e9c8b2_commercec56169e3` |
| `EAOSITabdc3f38_commerce_tenantb027a354_commerce4fa66c1f` |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce11918418` |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commerce584c362d` |
| `EAOSITd7db3977_commerce_tenant45fe7ac2_commerce78a78db5` |
| `EAOSIT69dfd0e6_academy_tenant53cc8607_academye0c83cdb` |
| `EAOSITabdc3f38_commerce_tenantb027a354_commercea1f4f028` |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce53810537` |
| `EAOSITf71adecc_commerce_tenant205c3235_commerce82226a05` |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commercec0e93fe5` |
| `EAOSITdcf62eba_commerce_tenant3215f94f_commerce6ab39ddb` |

Each name was checked again immediately before its `DROP DATABASE` statement: exact allow-list match, test-name pattern, not a protected name, `DB_ID` present, and zero sessions. Each statement named one database. `SINGLE_USER` was not used for this cleanup.

`SaaSManagementDB_DEV002_ApiTests` and `SaaSManagementDB_DEV002_PersistenceTests` were not on the server, so they were not dropped. Their fixtures now drop those exact names when the suites finish. After the API and persistence suites ran, both names were still absent.

## After

Final read, after the test suites:

| Database | State |
|---|---|
| `SaaSManagementDB` | ONLINE |
| `EAOS_commerce_tenant1de32389_commerce186bd46b` | ONLINE |
| `EAOS_commerce_tenantdadac49d_commerce91a04eb2` | ONLINE |
| `EAOS_academy_tenant81c77fcd_academyf7b20fe0` | ONLINE |
| `EAOS_academy_tenant7714ec69_academyebdfaafd` | ONLINE |

No `EAOSIT*` database remained. No `SaaSManagementDB_DEV002_*` database remained. Unrelated databases on the instance were not queried for deletion and were not dropped.

`SaaSManagementDB.control.Instance` still has the same four rows, all `Completed` / `ready`:

| Instance | Tenant | Application | Database |
|---|---|---|---|
| `commerce-186bd46b` | `tenant-1de32389` | commerce | `EAOS_commerce_tenant1de32389_commerce186bd46b` |
| `commerce-91a04eb2` | `tenant-dadac49d` | commerce | `EAOS_commerce_tenantdadac49d_commerce91a04eb2` |
| `academy-f7b20fe0` | `tenant-81c77fcd` | academy | `EAOS_academy_tenant81c77fcd_academyf7b20fe0` |
| `academy-ebdfaafd` | `tenant-7714ec69` | academy | `EAOS_academy_tenant7714ec69_academyebdfaafd` |

The development host was stopped only long enough to rebuild the locked `EAOS.Host` binary, then started again. It reported ready at `http://localhost:5000/health`. That restart uses the existing `SaaSManagementDB` catalog. It did not rebuild or reseed it.
