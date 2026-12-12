# Authorization experiments
OPA 1.x: run opa test labs/authorization -v using a locally installed reviewed release. Expected: same-tenant reads allowed, cross-tenant denied, writes denied. Input identity must come from validated token/server-side resource lookup, never from user-submitted permission fields.

OpenFGA model.fga is an initial relationship example; use local OpenFGA store and official CLI documentation to validate and write synthetic tuples school:a#viewer@user:alice. Check alice can_read school:a and cannot read school:b or write school:a. No production API integration yet. OpenFGA and SpiceDB are alternatives. OpenBao, Infisical, SPIRE, cert-manager, Trivy, Cosign and Falco require separately reviewed deployment and credentials.
