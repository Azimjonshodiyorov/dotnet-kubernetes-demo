# Universal Enterprise modules — initial vertical slice

The enterprise endpoints use signed OIDC sub and tenant_id claims, then check active membership and role in PostgreSQL on every operation. The existing School Catalog remains a separate demo and is NOT tenant-isolated. Do not expose its routes as a production multi-tenant service.

## Local lab
Start the existing Compose stack. Apply migration explicitly for an existing database volume (safe only in a reviewed test environment):
```bash
docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 < database/migrations/005_enterprise.sql
docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 < database/migrations/006_enterprise_rls.sql
docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 < database/migrations/007_enterprise_module_limits.sql
docker compose exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 < database/seed/enterprise-lab.sql
```
New volumes apply migration during initialization; the lab seed is always explicit. Compose enables Enterprise:LocalLab only in Development with identity disabled. Never expose that environment outside loopback. Use the Angular Enterprise panel or /api/enterprise/identity. Production requires a real OIDC issuer and token mapping; an operator must provision tenant, first member and quota in a controlled transaction, with the exact IdP subject and tenant_id. No public self-registration or password storage.

## Module boundaries
| Module | Implemented baseline | Remaining production work |
|---|---|---|
| Identity / Users / Permissions | OIDC membership, admin/editor/viewer, member update | IdP user lifecycle, MFA, SSO UI, granular roles, revocation and provisioning |
| Organization | Tenant-bound create/list/rename | Hierarchy, full lifecycle, tenant provisioning |
| Workflow | Draft, submit, independent admin approval/rejection, version check, transactional transition history | Configurable workflow definitions, escalation |
| Audit | Same-transaction action log and keyset list | Immutable external audit, resource details, retention |
| Notification | In-app inbox, send, mark read | Provider-specific dispatch, delivery state, preferences |
| Files | 1 MiB database attachment, safe download, admin deletion and atomic byte quota | S3/MinIO, antivirus, streaming and lifecycle |
| Reporting | Counts and queued summary | BI, scheduled reports, PDF/Excel, snapshots |
| Integration | Authenticated event inbox and key/payload deduplication | Signed partner webhooks, delivery, retry/DLQ and connector management |
| Jobs | Optional atomic SQL summary worker | General job scheduling, retry policy and observability |
| Search | Bounded tenant-scoped title search | Indexed full-text, relevance, pagination |
| Configuration / localization | Allowed setting keys, sample uz/ru/en labels | Complete UI translations, secret provider integration |
| Import/export | Bounded JSON name import, keyset JSON export | Streaming CSV/XLSX, staging and error reports |
| Quota / billing | Atomic document and file quota | Metering, subscriptions and invoices |
| Admin dashboard | Scoped counters | Real-time operational metrics and full UX |

Lists use bounded keyset pages. Migration 006 adds forced PostgreSQL RLS. The API sets a transaction-local tenant context and rejects unsafe runtime roles outside Development. Configure a separate ConnectionStrings:Enterprise login granted enterprise_api; configure ConnectionStrings:EnterpriseJobs with enterprise_jobs for the worker. Do not grant either login schema ownership, superuser, BYPASSRLS or CREATEROLE. Apply migration and provision initial tenant as an authorized migration administrator. Test pool reuse and cross-tenant writes before release. SQL is parameterized and fixed by operation; no arbitrary SQL endpoint. Document quota uses row locking; cross-tenant IDs never bypass tenant scope. A single quota row and aggregate counts may become bottlenecks under large loads. No scale, compliance or production readiness claim.

The new module code is a functional baseline intended for isolated testing; runtime checks, UI login, advanced providers and scale tests are outstanding. See docs/standards/readiness.md.

The RLS integration test is separate from existing API tests; no successful runtime test is claimed yet.

Migration 007 adds append-only workflow history, bounded file storage quota and indexes. Existing documents are represented by a current-state snapshot at migration time, not reconstructed history. Apply migrations before starting new module code; quota backfill requires a reviewed migration window. Keycloak's local realm includes an access-token mapper for administrator-managed tenant_id user attributes; do not permit users to edit this attribute themselves. The browser login flow is still not implemented.
