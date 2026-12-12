# .NET Kubernetes Demo

A school catalog learning lab for .NET 8, Angular, PostgreSQL, Docker and Kubernetes. Clean Architecture layers and observability included.

## Start locally
```bash
cp .env.example .env
# Edit POSTGRES_PASSWORD
docker compose up --build -d
bash scripts/smoke.sh
```
Open http://localhost:4200. See [architecture and Kubernetes guide](docs/architecture.md).

## Repository
- src: Domain, Application, Infrastructure, API
- frontend: Angular
- database: SQL migrations
- docker: multi-stage images
- k8s: Kustomize base and overlays, probes, HPA, PDB, TLS ingress
- observability: Prometheus, Grafana, Tempo
- tests: xUnit domain tests
- scripts: deploy, rollback, smoke checks

This is an educational, unauthenticated demo, not an audited production deployment. Redis and RabbitMQ containers are available but not yet integrated. Never commit real secrets.
