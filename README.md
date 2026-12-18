# .NET Kubernetes Demo

.NET 10, Angular 21 va PostgreSQL 16 asosida yangi loyiha yaratish uchun shablon. School Catalog misolida API so‘rovi, bazaga yozish va fon vazifalarini kuzatish mumkin. Katalog barcha tashkilotlar uchun umumiy. Tashkilotlar bo‘yicha ajratish `enterprise` sxemasida ishlaydi.

[Qo‘llanmalar](docs/guide/README.md) · [Komponentlar holati](docs/guide/STATUS.md) · [Fayllar xaritasi](docs/FILE-GUIDE.md) · [Muammolarni aniqlash](docs/troubleshooting.md)

## Yangi loyiha yaratish

.NET 10 SDK bilan asl repozitoriy ildizida bajaring. Shablondan olingan nusxada bu bosqichni o‘tkazib yuboring. Docker kerak emas. `Atlas` o‘rniga loyiha nomini yozing.

~~~powershell
dotnet new install .
dotnet new school-cloud -n Atlas -o ../Atlas
Set-Location ../Atlas
dotnet build Atlas.sln -c Release
~~~

[Shablonni moslashtirish](docs/START-UZ.md) bo‘limida `Course` modulini yaratish, SQL, API va ruxsatlarni ulash tartibi berilgan. [Lokal testlar](docs/guide/operations/05-test-labs.md) Docker talabiga qarab ajratilgan.

## Mavjud demoni ishga tushirish

Docker Engine va Compose v2 ishlayotgan bo‘lsa, loyiha ildizida PowerShell orqali bajaring.

~~~powershell
./scripts/start.ps1
docker compose ps
~~~

Skript yangi `.env` uchun lokal parollar yaratadi. Mavjud faylni saqlaydi. Eski bazadan foydalanayotgan bo‘lsangiz, avval [migratsiyalarni tekshiring](docs/OPERATIONS-UZ.md).

[Readiness](http://localhost:8080/health/ready) HTTP 200 qaytargach, [Angular](http://localhost:4200), [katalog API](http://localhost:8080/api/v1/schools) yoki [OpenAPI](http://localhost:8080/openapi/v1.json)ni oching. Standart lokal rejim anonim. [Linux, Keycloak va MinIO sozlamalari](docs/START-UZ.md) alohida berilgan.

## Loyiha qanday ishlaydi?

![Angular, API, ma’lumotlar bazasi va fon servislarining bog‘lanishi](docs/images/system-architecture.svg)

| Vazifa | Qo‘llanma |
|---|---|
| So‘rovni kod bo‘ylab kuzatish | [API va Worker](docs/architecture.md) · [Qatlamlar](docs/architecture/repository-layout.md) · [Angular](frontend/Demo.Angular/README.md) |
| Bazani o‘rganish | [Jadvallar va diagrammalar](docs/database/ARCHITECTURE-UZ.md) · [Sxemani tekshirish](database/inspect.sql) |
| Fayl va hisobotlar bilan ishlash | [MinIO, Excel, PDF, OCR va lokal imzo](docs/DOCUMENTS-UZ.md) |
| Kubernetes’ni o‘rganish | [25 ta maqola va amaliy mashq](docs/guide/devops/05-kubernetes-25.md) |
| Ruxsatlarni sozlash | [Keycloak va JWT](docs/guide/backend/10-identity-implementation.md) · [Enterprise modullari](docs/enterprise/modules.md) |
| Xatoni topish va tiklash | [Monitoring](observability/README.md) · [API](docs/runbooks/api-errors.md) · [PostgreSQL](docs/runbooks/postgres.md) · [Zaxiradan tiklash](docs/OPERATIONS-UZ.md) |
| Serverga tayyorlash | [Kubernetes va Helm](docs/deployment.md) · [Terraform](terraform/README.md) · [Tayyorlik mezonlari](docs/standards/readiness.md) |

## Texnologiyalarni tanlash

[Mahalliy portal](platform/README.md) orqali komponentlarni tanlab, loyiha rejasini eksport qilish mumkin. Repo ildizida `python -m http.server 8090 --bind 127.0.0.1` buyrug‘ini bajaring va [portalni oching](http://127.0.0.1:8090/platform/). [Laboratoriyalar](labs/README.md) alohida ishga tushiriladi. [Katta yuklama uchun arxitektura](docs/enterprise/scale-100m.md) loyihalash misoli bo‘lib, o‘lchangan unumdorlikni bildirmaydi.

[Adaptive Project Builder v2](platform/README.md#adaptive-project-builder-v2--first-implementation) tanlangan imkoniyatlar uchun bog‘liqliklarni hisoblaydi. Keycloak va MinIO uchun mavjud Compose fayllarini tanlaydi. Faqat rejalashtirilgan imkoniyat tanlansa, generator odatda to‘xtaydi.

[Arxitektura atlasi](docs/architecture/hyperscale/README.md) · [Modul uchun texnologiya tanlash](docs/architecture/hyperscale/modules.md) · [Hodisalarni boshqarish](docs/architecture/hyperscale/operations.md). Interaktiv xaritani ko‘rish uchun [atlas.html](docs/architecture/hyperscale/atlas.html) faylini lokal brauzerda oching.
