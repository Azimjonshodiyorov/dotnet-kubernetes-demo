# Yangi loyihani amalda boshlash

## 1. Toza nusxa yarating

Git orqali olingan, ichiga maxfiy fayllar qo‘shilmagan asl repoda .NET 10 SDK bilan quyidagilarni bajaring. Atlas o‘rniga harf bilan boshlanuvchi, bo‘shliqsiz C# nomini tanlang.

~~~powershell
dotnet new install .
dotnet new school-cloud -n Atlas -o ../Atlas
cd ../Atlas
dotnet build Atlas.sln -c Release
dotnet test Atlas.sln -c Release --no-build --filter "FullyQualifiedName!~PostgresTests"
~~~

Shablon solution, namespace, loyiha kataloglari, Dockerfile va CI yo‘llarini moslaydi. Avtomatik deploy workflowlari ko‘chmaydi. School modeli, demo bazasi, Redis kalitlari, queue va infratuzilma nomlari namuna sifatida qoladi. Bir nechta loyiha bitta bazani, Redis yoki brokerni bo‘lishmasin. Alohida baza, kalit prefiksi va RabbitMQ vhost ajrating. Yangi Git repoga qo‘shishdan oldin fayllarni ko‘rib chiqing.

## 2. Lokal ishga tushirish

[Eski bazani yangilash, monitoring va PITR](OPERATIONS-UZ.md)

Docker Desktop Linux konteynerlari bilan ishlasin. Mavjud .env faylini saqlang. Yangi fayldagi uchala parolni turli tasodifiy harf va raqamlar bilan almashtiring.

~~~powershell
if (!(Test-Path .env)) { Copy-Item .env.example .env }
docker compose config -q
docker compose up -d --build
docker compose ps
Invoke-RestMethod http://localhost:8080/health/ready
~~~

[Interfeys](http://localhost:4200) orqali maktab qo‘shing. [OpenAPI](http://localhost:8080/openapi/v1.json) orqali so‘rov va javob sxemalarini ko‘ring. Xatoda X-Request-Id qiymatini yozib oling. API ishlamasa docker compose logs api postgres buyrug‘idan boshlang.

~~~powershell
docker compose exec postgres psql -U demo -d demo -c "SELECT count(*) FROM schools"
docker compose exec postgres psql -U demo -d demo -c "SELECT count(*) FROM processed_events"
docker compose logs --tail 30 worker
docker compose down
~~~

Ikkinchi hisoblagich asinxron yangilanadi. down ma’lumotlar volume’ini saqlaydi. Init SQL faqat yangi volume uchun bajariladi. Mavjud baza uchun yangi versiyalangan migratsiyani avval test bazasida qo‘llang.

## 3. Birinchi mustaqil modul

| Mashq | Natijani tekshirish |
|---|---|
| Domain qatlamida Course yarating. Nomi va davomiyligi uchun qoidalarni yozing. | Bo‘sh nom va manfiy davomiylik unit testdan o‘tmasin. |
| Application ichida CreateCourse, validator va ICourseRepository yozing. | Xato buyruqda repository chaqirilmasligini test qiling. |
| Persistence ichida courses jadvali va parametrli SQL qo‘shing. | Event va asosiy yozuv bitta tranzaksiyada bo‘lsin. Rollback testida ikkalasi ham saqlanmasin. |
| Worker uchun alohida event turi va handler kiriting. | Bir event ikki marta kelganda biznes natijasi bir marta yozilsin. |
| WebAPI va Angular orqali ro‘yxat va forma yarating. | Yozish uchun courses.write rolini tekshiring. 400, 401, 403 va 201 javoblarini avtomatlashtiring. |

Keyingi mashq uchun worker’ni vaqtincha to‘xtating, maktab qo‘shing va outbox jadvalini tekshiring. Worker qayta ishga tushgach processed_events oshishini kuzating. Faqat ajratilgan lokal muhitda bajaring.

## 4. Production chegarasi

- Anonim kirish faqat Development va Auth__LocalDemo=true birga bo‘lganda ishlaydi. Lokal Compose shu rejimda. Uni internetga ochmang.
- API uchun Auth__Authority qiymatini HTTPS OIDC issuer manziliga, Auth__Audience qiymatini API identifikatoriga sozlang. Helm ishlatilsa secretName ko‘rsatgan Secret ichiga ikkala kalitni ham kiriting. PostgreSQL va broker ulanishlarini ham muhitga alohida bering.
- GET uchun yaroqli Bearer access token, POST uchun qo‘shimcha roles claim ichida schools.write talab etiladi. Angular namunasida login yo‘q. Real muhitda OIDC Authorization Code + PKCE yoki BFF ulang. Brauzerga client secret bermang.
- Health va metrics endpointlari ochiq. Ingress orqali faqat kerakli yo‘llarni chiqaring. TLS, monitoring tarmog‘i, zaxiradan tiklash, migratsiya va rollbackni stagingda sinang.
- API testlari xotiradagi repository va lokal imzo kalitidan foydalanadi. Haqiqiy PostgreSQL ulanishini tekshirish uchun DEMO_TEST_POSTGRES ni ajratilgan test bazasiga sozlab dotnet test buyrug‘ini filtrsiz bajaring. Compose smoke testi uchun Git Bash orqali bash scripts/smoke.sh ishlating.
