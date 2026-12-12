# Deployment alternatives
Use either Helm or Kustomize in a namespace, not both. First prepare images, PostgreSQL schema and demo-secret as described in architecture.md.
- Helm: helm upgrade --install demo helm/demo -n demo --create-namespace
- Argo CD: install Argo CD first; apply argocd/application.yaml, configure accessible image tags and database secret, then manually sync. Auto-sync is intentionally disabled.
- CI: GitHub Actions builds, runs domain tests and starts Compose for an API smoke test. It does not publish images or deploy to production.
- Terraform: optional AWS infrastructure example; see terraform/README.md.
