# Shablondan yangi loyiha yaratish

## 1. Docker talab qilmaydigan qism

.NET 10 SDK bilan repo ildizida bajaring. `Atlas` o‘rniga harf bilan boshlanuvchi C# nomini tanlang. Nusxani manba katalogidan tashqarida yarating.

~~~powershell
dotnet new install .
dotnet new school-cloud -n Atlas -o ../Atlas
Set-Location ../Atlas
dotnet build Atlas.sln -c Release
dotnet test Atlas.sln -c Release --no-build --filter "FullyQualifiedName!~PostgresTests&FullyQualifiedName!~EnterpriseStoreTests&FullyQualifiedName!~EnterpriseRlsTests"
Set-Location frontend/Atlas.Angular
npm ci
npm test
npm run build
Set-Location ../..
~~~

Angular uchun Node.js 22.12+ (22.x) yoki 24.x ishlating. Internet birinchi NuGet va npm paketlarini olish uchun kerak. [Frontend konfiguratsiyasi](../frontend/Demo.Angular/README.md) va [testlar](guide/operations/05-test-labs.md).

Shablon `Demo.` prefiksini solution, katalog, namespace, Dockerfile va CI ichida almashtiradi. `demo` nomli baza, RabbitMQ navbati, Redis prefiksi, Keycloak realm va Kubernetes namespace’ni har loyiha uchun alohida sozlang. `.env`, lokal IDE profillari va deploy workflowlari nusxalanmaydi. `Atlas` nomi bilan yaratilgan nusxada quyidagi `Demo.` yo‘llari `Atlas.` bo‘ladi.

## 2. Nimani olib o‘tish kerak

| Vazifa | Ko‘chiriladigan namuna | Moslash |
|---|---|---|
| Buyruqni tekshirish | [CreateSchoolValidator](../src/Demo.Application/Features/Schools/CreateSchoolValidator.cs), [School](../src/Demo.Domain/Schools/School.cs) | API maydonlari, domen qoidalari va SQL chegaralarini birga belgilang |
| Sahifalash, qidirish | [SchoolReadService](../src/Demo.Persistence/Features/Schools/SchoolReadService.cs) | Filter, tartib, indeks va sahifa limitini birga tanlang |
| To‘lov yoki buyurtmani ikki marta yozmaslik | [IdempotentSchoolCreator](../src/Demo.Persistence/Features/Schools/IdempotentSchoolCreator.cs) | Amal nomi, subyekt, tenant va qayta urinish muddatini moslang |
| Xabar yo‘qolishini kamaytirish | [Tranzaksiya](../src/Demo.Persistence/Features/Schools/PostgresSchools.cs), [Worker](../src/Demo.Worker/Services/OutboxWorker.cs) | Har hodisaga mos shartnoma, handler, routing va deduplikatsiya kerak |
| Tashkilotlar uchun ruxsat | [EnterpriseStore](../src/Demo.Persistence/Features/Enterprise/EnterpriseStore.cs), [RLS](../database/migrations/006_enterprise_rls.sql) | `tenant_id`, `sub`, a’zolik va alohida DB rollari. School katalogi umumiy |
| Yuklama va nosozlik | [Monitoring](../observability/README.md), [diagnostika](troubleshooting.md) | Servis nomi, SLO, alert chegarasi va qabul qiluvchi |

### Course misoli

Python 3.10+ bilan avval yaratiladigan fayllarni ko‘ring. `--apply` yangi fayllarni yozadi.

~~~powershell
python platform/cli.py module --entity Course --plural Courses
python platform/cli.py module --entity Course --plural Courses --apply
~~~

Generator domen, buyruq, validator va unit test yaratadi. Maktabga tegishli `Region` ni, masalan, `DurationMinutes` bilan almashtiring. Musbat davomiylikni domen, validator va jadvalda tekshiring. Keyin:

1. `database/migrations/010_courses.sql` ichida PK, kerakli FK va `CHECK(duration_minutes > 0)` bilan jadval yarating. Tenantli modulda kompozit kalit, RLS va tegishli GRANT’lar kerak. [Baza qurilishi](database/ARCHITECTURE-UZ.md).
2. Application qatlamida `ICourseRepository` va use case, Persistence qatlamida parametrli SQL yozing. DI uchun ikkala loyihada `DependencyInjection.cs` faylini yangilang.
3. `courses.read` va `courses.write` policy’larini JWT va provayderga qo‘shing. WebAPI’da `/api/v1/courses`, Angular’da alohida komponent oching.
4. Hodisa kerak bo‘lsa alohida tur va handler qo‘shing. Hozirgi consumer `SchoolCreated` kutadi. Boshqa payload’ni shu navbatga yubormang.
5. Yaroqsiz input, boshqa tenant, takroriy kalit, rollback va ro‘yxat tartibini sinang. [Qatlamlar xaritasi](architecture.md).

## 3. Docker mavjud bo‘lganda

Repo yoki hosil qilingan nusxa ildizida **bitta** rejimni tanlang.

~~~powershell
./scripts/start.ps1
./scripts/start.ps1 -Identity
./scripts/start.ps1 -Storage
./scripts/start.ps1 -Identity -Storage
~~~

[Start skripti](../scripts/start.ps1) yangi `.env` uchun har bir parolni alohida yaratadi. `-InitOnly` faqat fayl tayyorlaydi. Mavjud `.env` saqlanadi, yetishmagan kalitlarni [.env.example](../.env.example) bilan solishtiring. Linux’da `cp .env.example .env` qilib, namunaviy parollarni almashtiring, so‘ng `docker compose up -d --build` bajaring. Eski bazada [yetishmayotgan migratsiyalarni](OPERATIONS-UZ.md) avval qo‘llang.

| Manzil | Foydalanish |
|---|---|
| [Angular](http://localhost:4200) | Lokal rejimda anonim, Keycloak tanlansa `lab-admin` va `KEYCLOAK_LAB_PASSWORD` |
| [API](http://localhost:8080/scalar/v1) · [OpenAPI](http://localhost:8080/openapi/v1.json) | Development rejimida kontrakt |
| [Readiness](http://localhost:8080/health/ready) | PostgreSQL bilan aloqa |
| [Grafana](http://localhost:3000) | `admin` va `GRAFANA_PASSWORD` |
| [Prometheus](http://localhost:9090/targets) · [Alertmanager](http://localhost:9093) | Metrika manbalari va ogohlantirishlar |
| [Keycloak](http://localhost:8180) · [MinIO](http://localhost:9001) | Tanlangan qo‘shimcha servislar |

Standart anonim rejimda `bash scripts/smoke.sh` namuna yozadi, navbat va hisobotni tekshiradi. To‘liq `dotnet test Demo.sln -c Release` uchun Testcontainers Docker’dan foydalanadi. `docker compose down` standart servislarni to‘xtatib, volume’larni saqlaydi. Ixtiyoriy servislarni ham to‘xtatishda ishga tushirgan `-f` fayllarini aynan qayta ko‘rsating.

[Keycloak](guide/backend/10-identity-implementation.md) · [MinIO](guide/integration/07-object-storage.md) · [Kubernetes va Helm](deployment.md) · [Qaysi qismlar tayyor](guide/STATUS.md)
