# Enterprise Engineering Standards
2026-12-12 | Reference baseline, not a certification.

| Priority | Standard / capability | Acceptance evidence |
|---|---|---|
| P0 | Supported .NET 10 LTS | SDK, runtime images, packages compatible; CI green |
| P0 | Clean code, nullable, analyzers | dotnet format and build pass |
| P0 | OWASP ASVS / API security | Threat model, negative auth tests, review |
| P0 | OpenAPI / RFC 9457 | Versioned contract, error schemas, contract tests |
| P0 | PostgreSQL integrity | FK, unique, migration and restore tests |
| P0 | CI quality gates | Unit, integration, smoke and security checks |
| P1 | OpenTelemetry / SRE | RED metrics, trace correlation, SLO and alerts |
| P1 | Supply chain / SBOM / SLSA | Dependency inventory, artifact provenance, scan |
| P1 | Resilience | Timeouts, bounded retry, idempotency tests |
| P1 | GitOps / IaC | Immutable images, reviewed plan, rollback |
| P2 | Platform engineering | Self-service templates and optional services |

## Separate reference guides
- [Security](security.md)
- [API contracts](api.md)
- [Delivery and supply chain](delivery.md)
- [Reliability and SRE](reliability.md)
- [Architecture review](architecture.md)
- [Upgrade to .NET 10](dotnet-upgrade.md)

## Official sources
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [OWASP ASVS](https://github.com/OWASP/ASVS)
- [CNCF maturity model](https://maturitymodel.cncf.io/aspects/technology/)
- [OpenAPI](https://spec.openapis.org/oas/latest.html)
- [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)
- [OpenTelemetry](https://opentelemetry.io/docs/)
- [SLSA](https://slsa.dev/)
- [DORA](https://dora.dev/)
- [C4 model](https://c4model.com/)

[Local evidence](../guide/operations/05-test-labs.md) and [release gates](readiness.md). Verify the target commit in CI before release.
