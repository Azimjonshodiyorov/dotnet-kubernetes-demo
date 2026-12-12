# Enterprise starter acceptance gates

The target is a reusable and verified starter, not a numerical self-rating. A gate is passed only with evidence attached to the commit or PR.

| Area | Required evidence |
|---|---|
| Technology selection | ADR for each core dependency; optional profiles and removal path; supported versions and vulnerability review |
| Learning | Reproducible labs for success, concurrency, outage and recovery; expected observations and cleanup steps |
| Architecture | Dependency tests across all layers; approved reference module and contract consistency; no duplicate auth pipelines |
| Documentation | Commands checked against the current source; diagrams distinguish implemented, optional and planned components |
| Starter | Generate a differently named solution in a clean directory, restore/build/test it; validate Compose, manifests and Helm |
| Production | Green CI and secret/dependency scans; integration tests using real dependencies; load/SLO evidence; staging rollout/rollback; tested backup restore; TLS, authentication, authorization and network review |

## Remaining work (not yet validated)
- Confirm build and runtime after foundation corrections; inspect CI and secret-scan logs.
- Add generated-template smoke coverage and full dependency tests.
- Complete one identity configuration contract across deployment examples; test Keycloak and browser login.
- Add outbox batch/consumer reliability tests including duplicates, poison messages, outage and recovery.
- Evaluate trusted forwarded headers and distributed rate limiting against real cluster topology.
- Verify migrations, Helm/Kustomize, observability, GitOps and backup/restore in isolated environments.
- Add optional feature selection and deterministic module scaffolding only after a stable baseline.
- No cloud resources should be provisioned automatically by these checks.
