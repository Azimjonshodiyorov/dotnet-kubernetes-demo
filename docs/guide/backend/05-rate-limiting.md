# Rate limiting, quota va concurrency

[← Mundarija](../README.md)

## Nega kerak?
Abuse va overload vaqtida resurslarni himoya qiladi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Client --> Authentication --> Limiter
 Limiter -->|Ruxsat| API
 Limiter -->|Limit tugadi| R[HTTP 429]
```

## Qanday ishlaydi?
Har bir API jarayoni bir daqiqalik qat’iy vaqt oralig‘ida har bir kalit uchun 120 ta so‘rovga ruxsat beradi. Kalit sifatida foydalanuvchining `sub` qiymati olinadi. U bo‘lmasa, `RemoteIpAddress` ishlatiladi. Navbat yo‘q. Limitdan oshgan so‘rovga API 429 qaytaradi va kutish vaqti ma’lum bo‘lsa, uni `Retry-After` sarlavhasida yuboradi.

`/health/live`, `/health/ready` va `/metrics` bu limitdan chiqarilgan. Bir vaqtda bajarilayotgan so‘rovlar soni uchun alohida chegara o‘rnatilmagan.

## Yangi loyihada qanday qo'llanadi?
Bir nechta pod uchun yagona kvota kerak bo‘lsa, uni gateway’da yoki umumiy hisoblagich orqali boshqaring. NAT yoki proksi ortidagi anonim mijozlar bitta IP limitini bo‘lishishi mumkin. IP sarlavhalarini faqat ishonchli proksidan qabul qiling.

## Qanday tekshiriladi?
Ajratilgan lokal muhitda bitta jarayonga bir xil kalit bilan bitta vaqt oralig‘ida 121 ta katalog so‘rovi yuboring. Boshqa trafik bo‘lmasa, 121-so‘rov 429 qaytarishi kerak. `Retry-After` qiymatini va keyingi oraliqda so‘rov yana o‘tishini tekshiring.

## Repositorydagi amaliy manba
[Limit sozlamalari](../../../src/Demo.WebAPI/Extensions/ServiceCollectionExtensions.cs) · [Middleware tartibi va istisnolar](../../../src/Demo.WebAPI/Program.cs)
