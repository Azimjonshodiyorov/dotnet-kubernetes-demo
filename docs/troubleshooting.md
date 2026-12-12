# Troubleshooting
- Build: dotnet build Demo.sln; check SDK 8 and NuGet access.
- Local: docker compose ps; docker compose logs api postgres frontend.
- Kubernetes: kubectl -n demo get pods; kubectl -n demo describe pod POD; kubectl -n demo logs deployment/api.
- ImagePullBackOff: load images into kind or configure registry tags.
- Readiness: ensure database reachable and schema applied.
- TLS: install cert-manager or provision demo-tls manually; replace example hostname.
- Worker is a heartbeat example, not a queue consumer.
