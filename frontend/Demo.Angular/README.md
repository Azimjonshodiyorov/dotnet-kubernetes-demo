# Angular ilovasini ishlatish

## Lokal dasturlash

Loyiha ildizida Docker Compose sozlamalarini [lokal qo‘llanma](../../docs/START-UZ.md) asosida tayyorlang. Angular kodini o‘zgartirib, natijani darhol ko‘rish uchun 4200-portni bo‘sh qoldiring. Compose orqali frontend allaqachon ishlayotgan bo‘lsa, avval `docker compose stop frontend` buyrug‘ini bajaring.

```powershell
docker compose up -d --build api worker
cd frontend/Demo.Angular
npm ci
npm start
```

Node.js 22.12+ (22.x) yoki 24.x kerak. Brauzerda [localhost:4200](http://localhost:4200) ni oching. [Proxy](src/proxy.conf.json) `/api/**` so‘rovlarini `127.0.0.1:8080` ga yuboradi. Backend manzilini almashtirsangiz, Angular serverini qayta ishga tushiring. Docker ichida shu vazifani [NGINX](../../docker/nginx.conf) bajaradi.

Ilova kirish sozlamalarini ololmasa, [API konfiguratsiyasi](http://localhost:8080/api/auth/config) va [baza tayyorligi](http://localhost:8080/health/ready) ni tekshiring.

## Yangi loyihaga moslash

1. [main.ts](src/main.ts) umumiy HTTP interceptorni ulaydi. [AppComponent](src/app.component.ts) sessiya tayyor bo‘lgach biznes komponentlarini ko‘rsatadi. Maktablar o‘rniga o‘z komponentingizni ulang va sahifa sarlavhasini almashtiring.
2. [Katalog](src/catalog/catalog.component.ts) serverda qidirish va sahifalashni ko‘rsatadi. Bir xil shakl qayta yuborilganda `Idempotency-Key` saqlanadi. Qiymat o‘zgarsa, yozuv saqlansa yoki sahifa qayta ochilsa, keyingi urinish yangi kalit oladi.
3. [Enterprise oynalari](src/enterprise/enterprise.screens.ts) manzil, HTTP usuli va JSON namunasini belgilaydi. Fayl arxivlash tugmasi `storageEnabled` yoqilganda chiqadi. Har bir amal uchun ruxsatni API tekshiradi.
4. [Sessiya](src/auth/auth-session.ts) va [xato xabarlari](src/request-error.ts) boshqa modullarda ham ishlaydi. `HttpClient` orqali `/api/` ostidagi nisbiy manzillarni chaqiring.

## Kirish

`GET /api/auth/config` anonim rejim uchun `enabled: false` qaytarishi kerak. Sozlamani yuklash xatosida ilova kirish oynasida qoladi.

OIDC rejimida API `authority`, `clientId` va `scope` beradi. Provayderda public client, Authorization Code va PKCE S256 yoqilsin. Lokal kirish hamda chiqishdan so‘ng qaytish manzili `http://localhost:4200/`, ruxsat etilgan origin `http://localhost:4200`. Boshqa muhitda HTTPS va o‘sha ilovaning manzilini ishlating. Brauzerga client secret berilmaydi.

Token shu brauzer varag‘ining `sessionStorage` xotirasida saqlanadi. Provayder refresh token berganda sessiya yangilanadi. Token muddati tugasa yoki API 401 qaytarsa, ilova qayta kirishni taklif qiladi. 403 esa amal uchun huquq yetishmasligini bildiradi. Katalog uchun `schools.read` va `schools.write`, enterprise uchun `tenant_id`, foydalanuvchi identifikatori va tegishli tashkilotda a’zolik kerak.

## Tekshirish

Frontend katalogida buyruqlarni navbat bilan bajaring.

```powershell
npm test
npm run build
```

Vitest testlari HTTP so‘rovlarini xotirada ushlaydi. Haqiqiy provayder bilan kirish va chiqish uchun OIDC sozlangan lokal muhit kerak. Build natijasi `dist/demo/browser` ichida bo‘ladi.
