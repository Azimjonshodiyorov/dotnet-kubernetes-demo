# Architecture and lab guide

Browser → frontend NGINX → API Service → ASP.NET Core → PostgreSQL.
Domain holds business rules, Application owns use cases, Infrastructure implements persistence, API is composition root.

## Local lab
Install Docker Compose v2. Copy .env.example to .env and replace the password with an alphanumeric local password. Run docker compose up --build -d. UI: http://localhost:4200; API: http://localhost:8080/api/schools; Grafana: http://localhost:3000; Prometheus: http://localhost:9090. Run bash scripts/smoke.sh. PostgreSQL initialization executes only on a fresh volume. Never delete a volume containing valuable data.

## Kubernetes
Use a local kind cluster. Build demo-api:local, demo-worker:local and demo-frontend:local with the two Dockerfiles, then kind load docker-image demo-api:local demo-worker:local demo-frontend:local. Provision a PostgreSQL instance reachable from the cluster and apply database/migrations/001_init.sql there. Set POSTGRES_CONNECTION in your local shell, run bash scripts/deploy.sh development, then kubectl -n demo port-forward svc/frontend 4200:80.
Production overlay requires registry-hosted versioned images (replace local image references), metrics-server, ingress controller, real hostname and TLS secret. Do not expose this unauthenticated demo publicly. Use an authenticated API, secret manager, backups, network policies and security review first.

## Current scope
PostgreSQL create/list use case, Angular UI, health checks, Prometheus metrics and OTLP tracing are implemented. Redis and RabbitMQ are provisioned locally for later exercises but not wired into request processing. No full CRUD, authentication, transactional outbox, worker, Loki, or cloud deployment validation yet. Package versions are demo pins, not a security certification. Terraform creates billable resources only if explicitly applied. CI and real cluster execution must be verified.

Worker currently emits heartbeat logs only. Persistence is separated from infrastructure. Optional network policy, external secret and certificate manifests require explicit installation.
