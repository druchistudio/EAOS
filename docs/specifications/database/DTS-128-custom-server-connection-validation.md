## Document control

| Field | Value |
|---|---|
| Document ID | DTS-128 |
| Title | Custom Server Connection Validation |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define the secure onboarding, validation and ongoing health process for a tenant-selected client-managed database server.

## 2. Scope and exclusions
Endpoint and credential validation, network reachability, provider compatibility, least privilege, encryption, secret storage, revalidation and revocation. Excludes tenant routing (DTS-126) and backup responsibility allocation (DTS-133).

## 3. Normative architecture constraints
- Client Custom Server is an approved tenant database mode, not permission to bypass platform controls.
- Physical endpoints and credentials are treated as untrusted input.
- Tenant/product context and subscription entitlement must be validated before registration.
- Secrets are never stored in plaintext application metadata or returned to clients.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS128-FR-001 | Custom server registration shall require an authorized tenant administrator workflow. | Must |
| DTS128-FR-002 | The platform shall validate provider/version, connectivity, TLS and required database permissions before activation. | Must |
| DTS128-FR-003 | Endpoint validation shall prevent access to prohibited network ranges and metadata services. | Must |
| DTS128-FR-004 | Credentials shall be stored in an approved secret store and referenced indirectly. | Must |
| DTS128-FR-005 | Validation shall use least-privilege checks and shall not create unnecessary privileged accounts. | Must |
| DTS128-FR-006 | Connection configuration shall be revalidated after material changes and on defined health events. | Must |
| DTS128-FR-007 | Revoked or failed configurations shall be disabled safely and audited. | Must |

## 5. Proposed design and contracts
### 5.1 Registration workflow
1. Verify administrator authorization and tenant entitlement.
2. Accept provider and endpoint details through a protected channel.
3. Normalize and validate host, port, database identifier and TLS requirements.
4. Apply network egress policy and block prohibited destinations.
5. Retrieve credentials through a one-time protected flow.
6. Test authentication, required permissions, schema compatibility and transaction behavior.
7. Store secrets in the approved secret boundary; persist only secret references and non-sensitive metadata.
8. Mark the configuration Pending, Validated, Active, Degraded or Revoked.

### 5.2 Network safety
Validation must defend against SSRF, DNS rebinding, redirect abuse, IPv4/IPv6 alternate representations, private/link-local/reserved ranges and changes between validation and connection. The exact network policy requires security review.

### 5.3 Ownership and responsibility
The tenant owns server availability, infrastructure patching and backup unless a separate service agreement states otherwise. EAOS still enforces application-level access, supported schema and secure credential handling.

## 6. Data, consistency and lifecycle considerations
Store provider, logical endpoint identity, database identifier, TLS mode, validation timestamp, compatibility state, secret reference and configuration version. Do not persist raw credentials in tenant metadata.

## 7. Security and privacy
Require TLS with certificate validation according to the approved policy. Prevent DNS rebinding and egress to internal control planes. Limit database permissions to required schemas/operations.

## 8. Failure handling and operations
Record validation result, latency, failure category and last successful connection. Provide safe remediation guidance without echoing secrets or internal network details.

## 9. Testing and verification
Test SSRF and DNS rebinding cases, IPv6 edge cases, credential rotation, revoked secrets, insufficient permissions, provider mismatch, TLS failure and network outage.

## 10. Dependencies
Upstream: DTS-125–126, DTS-228. Coordination: DTS-129, DTS-133, DTS-232, DTS-235.

## 11. Open decisions
- OD-128-01: Define allowed network destination policy and private-network exception process.
- OD-128-02: Select secret store and credential rotation workflow.
- OD-128-03: Define required DB permissions for each supported provider.
- OD-128-04: Clarify support boundary and service responsibility for tenant-managed backups.

## 12. Acceptance criteria
- The DTS-128 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
