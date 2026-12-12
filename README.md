# .NET Kubernetes Demo
School catalog learning lab. See [architecture](docs/architecture.md), [deployment](docs/deployment.md), [troubleshooting](docs/troubleshooting.md).
Open Demo.sln in Visual Studio or Rider. Copy .env.example to .env, change the password, then run:
```bash
docker compose up --build -d
bash scripts/smoke.sh
```
UI: http://localhost:4200. API: http://localhost:8080/api/schools.
This is not production-ready: no authentication, queue consumer or cache implementation yet. Do not expose publicly. Integration tests need DEMO_TEST_POSTGRES. Terraform can incur costs; never apply without review.
