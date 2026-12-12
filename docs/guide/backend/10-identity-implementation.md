# Identity, JWT va permission
```mermaid
sequenceDiagram
 Browser->>Keycloak: OIDC authorization code + PKCE
 Keycloak-->>Browser: Access token
 Browser->>API: Bearer token
 API->>API: issuer/audience/signature/expiry + permission
 API-->>Browser: 200 yoki 401/403
```
Local Compose is an explicitly unauthenticated Development lab bound to localhost. Production refuses disabled authentication. Set Identity__Enabled=true, Identity__Authority=https://your-idp/realms/demo, Identity__Audience=demo-api. Keycloak optional compose imports realm and roles; create users and assign roles in admin UI. Angular OIDC login is not implemented. Issuer/discovery URL must be reachable by both client and API. OpenAPI and Scalar are Development-only. Role-to-permission mapper is not a tenant ownership check. Never expose local demo publicly.
