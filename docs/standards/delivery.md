# DevSecOps and supply chain
```mermaid
flowchart LR
 PR --> Build --> Test --> Scan --> SBOM --> Artifact --> Staging --> Approval --> Production
```
- Pull requests: review, protected main, CODEOWNERS, required green CI.
- Restore locked dependencies; audit NuGet and npm, scan secrets and containers.
- Generate CycloneDX or SPDX SBOM; sign artifact and provenance; deploy immutable digest.
- Least privilege CI credentials; prefer short-lived OIDC to permanent cloud keys.
- GitOps: reviewed desired state; avoid unreviewed production sync; rollback compatible with DB migrations.
- DORA: track delivery throughput and instability from real deployment/incident data, not individual productivity.
- SLSA level claims require actual evidence; a workflow alone does not establish compliance.
The source repository includes manual image publishing, SBOM and signing workflows. Verify the run for the exact revision and configure branch protections in the target repository.
Sources: https://slsa.dev/ and https://dora.dev/
