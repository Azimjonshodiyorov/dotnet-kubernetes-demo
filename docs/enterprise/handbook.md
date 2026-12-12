# Senior Developer / Team Lead Handbook

## New project blueprint
1. Requirements: actors, business invariants, workflows, data sensitivity, SLA/SLO, RPO/RTO.
2. Context diagram: external actors, systems, trust boundaries.
3. Domain: entities, value objects, use cases; modular monolith first unless independent deployment is justified.
4. Database: ERD, keys, cardinality, constraints, migration and indexes from query evidence.
5. API: contracts, status codes, validation, pagination, versioning, idempotency.
6. Security: identity provider OIDC/JWT validation, role/permission policies, tenant isolation, audit, least privilege, secret rotation. Demo does not implement full auth.
7. Reliability: timeouts, bounded retries, queue DLQ, outbox/inbox, cache consistency, load test.
8. Observability: structured logs, trace correlation, RED metrics (rate/errors/duration), saturation, SLO alert.
9. Delivery: build/test/security scan, immutable artifact, staging, migration, approval, rollback.
10. Operations: runbooks, ownership, restore drills, incident review, dependency lifecycle.

## Architecture selection
| Approach | When | Trade-off |
|---|---|---|
| Modular monolith | Small/medium team, shared transactions | Simpler deploy, module boundaries matter |
| Microservices | Independent team/deploy/scale need | Network failure, data consistency, ops cost |
| Vertical slice | Features evolve independently | Common conventions required |
| CQRS | Read/write complexity genuinely differs | More models and synchronization |
| Event-driven | Asynchronous decoupling | At-least-once delivery, ordering, observability |
Do not add abstractions without a problem. ADR documents the reason, alternatives and consequences.

## Quality gate
- Build and unit/architecture/integration tests green.
- Contract and load tests for key paths; Testcontainers/WireMock/k6/Playwright as needed.
- Secret/vulnerability scans, auth negative tests, tenant access checks.
- SQL EXPLAIN, connection budget, indexes, migration locking.
- Health probes, resource requests/limits, rollback plan.
- Alerts and runbooks with owner, escalation, severity.

## Interview / review questions
- Why does Application own the port and not Infrastructure?
- How can outbox publish duplicate messages? Where is consumer idempotency?
- What happens when Redis is down, replica is lagging, or DB pool exhausted?
- Why does liveness not check DB? What is readiness?
- Why is local rate limit not a cluster-wide quota?
- What is the difference between retry, timeout and circuit breaker?
- How do you restore PostgreSQL to a point in time?
- When should you not use Kubernetes or microservices?

## Templates
[ADR](../adr/000-template.md), [Incident runbook](../runbooks/api-errors.md), [Database runbook](../runbooks/postgres.md). These are starting points; customize service owners and SLOs before production.
