# Repository strukturasi

Backend qatlamlar bo‘yicha, biznes kod esa har bir qatlam ichida feature bo‘yicha joylashadi. C# namespace va API kontraktlari o‘zgarmaydi.

```text
src/
  Demo.Domain/Schools/
  Demo.Application/Features/Schools/
  Demo.Persistence/Features/Schools/
  Demo.Infrastructure/Features/Schools/
  Demo.WebAPI/Controllers/Schools/
  Demo.WebAPI/Controllers/Catalog/
  Demo.Shared/Schools/
  Demo.Worker/Services/
tests/
  Demo.UnitTests/Schools/
  Demo.IntegrationTests/
  Demo.ArchitectureTests/
frontend/Demo.Angular/      # Angular app
platform/                   # Development portal and generator
labs/                       # Independent experiments
database/                   # Migrations, SQL and seed
docker/ k8s/ helm/ argocd/   # Deployment; stable paths
terraform/ observability/   # IaC and telemetry
scripts/ docs/ .github/     # Automation and documentation
```

Yangi modul: Application/Features/<Feature>, Persistence/Features/<Feature>, Domain/<Feature>, Controllers/<Feature> va mos test kataloglari. Faqat kerakli qatlamlarda fayl yarating. Umumiy middleware, konfiguratsiya va DI o‘z joyida qoladi. Infrastruktura kataloglari Compose/CI/Helm yo‘llarini saqlash uchun ko‘chirilmagan.

Enterprise feature: `Application/Features/Enterprise`, `Persistence/Features/Enterprise`, `WebAPI/Controllers/Enterprise`, `Worker/Services/Enterprise`, `frontend/Demo.Angular/src/enterprise`, `database/migrations/005_enterprise.sql`, `tests/Demo.IntegrationTests/Enterprise`. Subfeatures are grouped into Administration, Workflow, Notifications, Data and Integration rather than introducing a new project for every small capability.
