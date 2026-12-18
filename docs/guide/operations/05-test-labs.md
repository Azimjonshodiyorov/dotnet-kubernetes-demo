# Tekshiruvlar

Repo ildizida Docker talab qilmaydigan testlarni bajaring. Git va PowerShell 7 bilan [hujjatlar tekshiruvi](../../../scripts/check-docs.ps1) Git kuzatayotgan Markdown fayllaridagi mahalliy havolalar va rasmlar mavjudligini tekshiradi. Har bir yangi mavzuni [mundarijaga](../README.md) qo‘shing. CI ham bu tekshiruvni bajaradi. Tashqi URL va sahifa ichidagi sarlavhalar tekshirilmaydi.

~~~powershell
pwsh -NoProfile -File scripts/check-docs.ps1
dotnet restore Demo.sln
dotnet build Demo.sln -c Release -m:1 --no-restore
dotnet test Demo.sln -c Release --no-build -m:1 --filter "FullyQualifiedName!~PostgresTests&FullyQualifiedName!~EnterpriseStoreTests&FullyQualifiedName!~EnterpriseRlsTests"
python -B -m unittest discover -s platform/tests -v
node --check platform/app.js
Set-Location frontend/Demo.Angular
npm ci
npm test
npm run build
~~~

2026-12-12 dagi lokal natija — .NET yig‘ilishi 0 xato va 0 ogohlantirish, Docker’siz 27 ta .NET testi, 8 ta Angular testi va 5 ta Python testi o‘tdi. Angular CLI bevosita Node 24 orqali chaqirildi. JWT va API testlari sun’iy imzo va xotiradagi repository’dan foydalanadi. WireMock tashqi HTTP javobini taqlid qiladi. OIDC testlari brauzer va haqiqiy Keycloak orasidagi to‘liq siklni qamramaydi.

Repo ildizidagi quyidagi buyruqlar konfiguratsiyani klasterga jo‘natmasdan ko‘radi. Compose va uchta Kustomize overlay lokal renderdan o‘tdi. Terraform format tekshiruvi o‘tdi. Providerlar to‘liq yuklanmagani uchun `terraform validate` yakunlanmadi.

~~~bash
docker compose config -q
docker compose -f docker-compose.yml -f docker/optional/storage.compose.yaml -f docker/optional/keycloak.compose.yaml config -q
kubectl kustomize k8s/overlays/development
kubectl kustomize k8s/overlays/staging
kubectl kustomize k8s/overlays/production
~~~

## Docker bilan alohida bosqich

~~~bash
dotnet test Demo.sln -c Release
docker compose up -d --build
bash scripts/smoke.sh
~~~

Bu bosqich lokal sessiyada yakunlanmadi. Testcontainers vaqtinchalik PostgreSQL ochadi. `EnterpriseStoreTests` biznes amallarini, `EnterpriseRlsTests` tenant izolatsiyasini sinaydi. Smoke testi anonim lokal bazaga `Smoke-*` yozuvini qo‘shadi, readiness, katalog, metrika, yordam qidiruvi, RabbitMQ natijasi va ClickHouse hisobotini tekshiradi. Login, MinIO, tashqi xabarlar, yuklama, PITR, Helm deploy va cloud muhiti alohida tekshiriladi.
