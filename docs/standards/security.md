# Security baseline — OWASP ASVS
```mermaid
flowchart LR
 Client --> Gateway --> API
 IdP --> API
 API --> Policy --> Resource
 SecretStore --> API
 API --> Audit
```
- Identity: OIDC provider, issuer/audience/signature/expiry validation, short-lived access tokens. Refresh lifecycle belongs to IdP.
- Authorization: deny by default; verify object ownership and tenant on every request. RBAC alone does not prevent cross-tenant access.
- Input: DTO allowlist, size limits, parameterized SQL, file validation, SSRF egress restrictions.
- Secrets: environment/secret store; no credentials in logs, Git, image or Terraform outputs. Rotate and audit.
- Transport: TLS, trusted proxy, explicit CORS; cookie-based sessions require CSRF defense.
- Verify: unauthorized 401, forbidden 403, cross-tenant request, expired token, injection, mass assignment and abuse tests.
- Current demo: authentication not implemented; public deployment prohibited until controls verified.
Source: https://github.com/OWASP/ASVS