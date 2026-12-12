# .NET Kubernetes Demo — reusable starter template

.NET 8 + Angular + PostgreSQL + Redis + RabbitMQ. Clean Architecture, Outbox, Docker, Kubernetes, Helm, Terraform va Observability o'quv shabloni.

## Boshlash
```bash
cp .env.example .env
docker compose up --build -d
bash scripts/smoke.sh
```
Windows: Copy-Item .env.example .env. Eski DB volume bo'lsa 002_outbox.sql migratsiyasini alohida qo'llang.
UI: http://localhost:4200; API: http://localhost:8080/api/schools; Grafana: http://localhost:3000.
## Qo'llanma
- [O'zbekcha arxitektura: nima va nega?](docs/UZBEK-ARCHITECTURE.md)
- [Deployment](docs/deployment.md)
- [Troubleshooting](docs/troubleshooting.md)
- [Terraform](terraform/README.md)
## Cheklov
O'quv namunasi; authentication yo'q. Public internetga chiqarmang. CI va real cluster natijasini tekshiring. AWS apply xarajat qiladi. Redis eventual consistency, RabbitMQ at-least-once. Loki log shipping alohida sozlanadi.
