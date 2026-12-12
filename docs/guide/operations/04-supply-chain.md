# Supply chain va quality gate

```mermaid
flowchart LR
 Source --> SecretScan --> Build --> Trivy --> SBOM
 Build --> Registry --> Digest --> Cosign
```

Gitleaks Git history ichidagi secretlarni tekshiradi. Trivy image vulnerability scan qiladi. CycloneDX SBOM tarkibni inventarizatsiya qiladi. Publish workflow GHCR image digestni Cosign orqali OIDC keyless sign qiladi. Registry environment approval va GitHub package permissions kerak. Workflow manual: bu commit image publish yoki sign qilinganini anglatmaydi. Production CDdan oldin cosign verify, trusted issuer/identity va digest policy qo'shing. Workflow action taglarini security reviewdan keyin full commit SHA bilan pinlang.
