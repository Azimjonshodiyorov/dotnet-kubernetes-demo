# Deployment
Local: docker compose up --build -d.
Kubernetes: build all three images using bash scripts/build.sh, load into kind, provision reachable PostgreSQL and apply the SQL migration. Set POSTGRES_CONNECTION and run bash scripts/deploy.sh development. Staging and production overlays are alternative targets.
Helm is an alternative to Kustomize; the existing Helm chart covers API and frontend only.
Argo CD manifest uses development overlay and manual sync.
CD workflows are manually triggered and require environment-specific KUBE_CONFIG, REGISTRY_PREFIX, prepublished images, existing database and secret; the runner needs cluster network access, kubectl and kustomize. Production additionally requires real ingress hostname, TLS and metrics-server. No image publishing workflow or actual deployment is configured.
Security workflow reports vulnerable NuGet packages and audits npm; the NuGet listing is informational, not an enforced gate.
Terraform root example can create billable AWS VPC/EKS resources. Additional module folders and environment folders are documentation scaffolds, not fully implemented infrastructure.
