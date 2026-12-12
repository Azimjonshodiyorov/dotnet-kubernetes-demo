# Engineering instructions

- Inspect the existing module and adjacent implementations before modifying code. Preserve repository terminology, architectural boundaries and naming conventions. Do not invent generic names or add unnecessary abstractions.
- Prefer the smallest complete change. Reuse existing services, validators, contracts, SQL and test patterns. Do not copy known defects into new modules.
- Treat the School Catalog as a replaceable example, not a universal business model. Keep optional infrastructure optional.
- Use centralized NuGet versions. Keep templates, documentation, container settings and tests in sync when changing contracts.
- Do not weaken auth, secret scanning or tests to make CI green. Never use real credentials or deploy infrastructure without explicit authorization.
- Before reporting completion, run applicable build, tests, Compose validation and smoke checks. Report exact commands and results; distinguish unrun tests from passes.
- For production-readiness claims, require evidence for the gates in docs/standards/readiness.md. User-facing explanations should be in Uzbek unless requested otherwise.

- Place feature-specific files together within each existing project layer. See docs/architecture/repository-layout.md. Preserve namespaces and public contracts during file-only moves; update the scaffold and documentation when paths change.
