# Hujjat va hisobot markazi

**Enterprise → Hisobotlar → Hujjat va hisobot yaratish** orqali CSV jadvalni guruhlang, Excel yoki PDF yarating va ish raqami bilan yuklab oling. Avval [sample.csv](../services/documents/sample.csv) bilan sinang. Bu ixtiyoriy lokal modul. Eski 1 MiB biriktirma va arxiv API o‘zgarishsiz qoladi.

![Angular hisobot oynasi, namuna qiymatlar bilan](images/documents.png)

## Ma’lumot qayerdan o‘tadi?

```mermaid
flowchart TD
 A[Angular] -->|8 MiB bo‘laklar| B[.NET API]
 B -->|A’zolik va rol| P[(PostgreSQL)]
 B -->|Ichki token va egasi| C[Document API]
 C -->|Multipart| D[(MinIO)]
 C -->|Faqat ish yo‘li| E[RabbitMQ]
 E --> F[Python worker]
 F -->|Manba| D
 F --> G{32 MiB gacha?}
 G -->|Ha| H[ClamAV]
 G -->|Katta CSV| I[Matnni qatorlab o‘qish]
 H -->|Toza CSV| I
 H -->|Office| J[Gotenberg]
 H -->|Rasm yoki PDF| K[Tesseract yoki pypdf]
 H -->|Xato| X[failed]
 I --> L[CSV, XLSX yoki PDF]
 J --> M[Natija va SHA-256]
 K --> M
 L --> M
 M --> D
 D -->|Tayyor fayl| C
 C --> B
 B --> A
```

.NET a’zolikni har so‘rovda tekshiradi. Faqat admin va editor kiradi. Tenant UUID va foydalanuvchi subject qiymatidan SHA-256 orqali egaga xos yo‘l tuziladi. MinIO ichida `processing/<owner>/<uuid>/` ostida job, source, state va result saqlanadi. Worker navbati `documents.v1`. Hisobot ma’lumotlari yuklangan fayldan olinadi. Serverda SQL matni qabul qilinmaydi.

## 1. Ishga tushirish

Repo ildizida Bash yoki Git Bash, Docker Compose v2, Node.js 22.12+ kerak. Docker uchun ClamAV bazasi, Office va asosiy demo servislariga yetadigan RAM hamda worker vaqtinchalik diski ajrating. Mavjud .env faylni saqlang.

```bash
test -f .env || cp .env.example .env
grep -q '^DOCUMENT_TOKEN=' .env || echo "DOCUMENT_TOKEN=$(openssl rand -hex 32)" >> .env
```

**Mavjud MinIO uchun** .env ichida DOCUMENT_S3_ENDPOINT ni konteynerdan ochiladigan HTTPS manzilga, DOCUMENT_BUCKET ni mavjud yopiq bucket nomiga sozlang. MINIO_ROOT_USER va MINIO_ROOT_PASSWORD nomli demo parametrlariga faqat shu bucketning processing/ prefiksida o‘qish, yozish, multipart yaratish, qismlarni ko‘rish va yakunlash huquqli xizmat kalitlarini kiriting. Haqiqiy root kalitini ishlatmang. Ushbu usul ikkinchi MinIO yaratmaydi.

```bash
dc() { docker compose -f docker-compose.yml -f docker/optional/documents.compose.yaml "$@"; }
```

**Alohida lokal demo uchun** yuqoridagi funksiya o‘rniga quyidagini ishlating. Alohida test rekvizitlari bilan storage overlay demo-archive bucket yaratadi. Tashqi endpoint va bucket parametrlarini olib tashlang.

```bash
dc() { docker compose -f docker-compose.yml -f docker/optional/storage.compose.yaml -f docker/optional/documents.compose.yaml "$@"; }
```

Tanlangan variantni ishga tushiring. ClamAV birinchi marta virus bazasini yuklaydi. U tayyor bo‘lguncha kichik fayllar tekshiruvdan o‘tmaydi.

```bash
dc config -q
dc up -d --build
dc ps
dc logs --tail=50 clamav document-api document-worker
cd frontend/Demo.Angular
npm ci
npm start
```

[Angular](http://localhost:4200) oynasida Hisobotlar bo‘limini oching. Demo API 127.0.0.1:8080 da ishlaydi. Lokal rejimda foydalanuvchilar bitta lab-admin shaxsini ulashadi. Uni internetga ochmang. To‘xtatish uchun Ctrl+C, repo ildiziga qaytib `dc down` bajaring.

## 2. Birinchi Excel va PDF

1. CSV → Excel ni tanlang va sample.csv yuklang. UTF-8, birinchi qatorda takrorlanmaydigan ustun nomlari va vergul ajratgichi kerak.
2. Filtr ustuniga **Viloyat**, aniq qiymatga **Toshkent**, guruhlashga **Tuman** yozing. Katta-kichik harf muhim. Ustunlar maydonini bo‘sh qoldiring.
3. Tayyorlash tugmasini bosing. 100% faqat yuklash tugaganini bildiradi. UUID ni saqlang. Holatni tekshirish tugmasini bosing. Tayyor bo‘lganda faylni yuklab oling.

| Guruh | Soni |
|---|---:|
| Chinoz | 2 |
| Parkent | 1 |

4. Guruhlashni bo‘shating. Ustunlarga **Maktab,Oquvchi** yozing. Bir xil filtr bilan uchta qator chiqadi. Guruhlash yoqilganida faqat guruh va qatorlar soni chiqadi.
5. CSV → PDF va QR ni tanlab sarlavha kiriting. QR ichida ish UUID raqami bor. U imzo haqiqiyligini tasdiqlamaydi.

| Amal | Shart va natija |
|---|---|
| CSV → XLSX yoki CSV | 10 GiB gacha kirish, 128 ustun, 32 767 belgigacha katak. XlsxWriter har 1 048 575 ma’lumot qatoridan keyin yangi varaq yaratadi. |
| CSV → PDF | 32 MiB gacha, 8 ustun va 10 000 natija qatorigacha. Juda uzun matn sig‘masa Excel tanlang. |
| DOCX yoki XLSX → PDF | 32 MiB gacha. Gotenberg orqali LibreOffice konvertatsiyasi. |
| PDF → TXT | Matn qatlami mavjud PDF kerak. Skanerlangan sahifa uchun rasm OCR amalidan foydalaning. |
| JPG yoki PNG → TXT | Tesseract uzb, rus va eng. Natijani asl nusxa bilan solishtiring. |

## 3. API orqali sinash

Quyidagi buyruqlar repo ildizidan lokal demo uchun. OIDC yoqilsa har so‘rovga Authorization Bearer tokenini kiriting.

```bash
base=http://127.0.0.1:8080/api/enterprise/processing
file=services/documents/sample.csv
size=$(wc -c < "$file")
id=$(curl -fsS -H 'Content-Type: application/json' -d "{\"mode\":\"xlsx\",\"size\":$size,\"group\":\"Tuman\"}" "$base" | jq -r .id)
curl -fsS -X PUT -H 'Content-Type: application/octet-stream' --data-binary "@$file" "$base/$id/1"
curl -fsS -X POST "$base/$id"
curl -fsS "$base/$id"
# status ready bo‘lgandan keyin
curl -fsS "$base/$id/result" -o report.xlsx
sha256sum report.xlsx
```

Katta faylda birinchi javobdagi partSize bo‘yicha bo‘ling. PUT raqami 1 dan boshlanadi. Faqat oxirgi bo‘lak kichik bo‘lishi mumkin. Xuddi shu raqamni yakunlashdan oldin qayta yuborish mumkin. UI vaqtinchalik uzilishda bo‘lakni uch marta qayta urinadi. Sahifa yopilganda upload avtomatik tiklanmaydi. Natija katta bo‘lsa curl orqali diskka yozing, Angular yuklab olishda Blob ishlatadi.

## 4. PDF ni lokal imzolash

Python 3.12 va o‘zingizga tegishli PKCS#12 kalit kerak. Kalitni repodan tashqarida saqlang. Parol terminalda so‘raladi. Imzolangan nusxa alohida yaratiladi. Ishonchli ildiz sertifikatini mustaqil oling.

```bash
cd services/documents
python -m venv .venv
source .venv/bin/activate
python -m pip install pyHanko==0.38.2
python sign.py ~/report.pdf --key ~/keys/signer.p12 --out ~/signed.pdf
python sign.py ~/signed.pdf --verify ~/keys/root.pem
```

Windows PowerShell uchun aktivatsiya buyrug‘i `.venv\Scripts\Activate.ps1`. Tekshiruv oflayn, tarmoqdan sertifikat yoki bekor qilish ro‘yxatini olmaydi. E-IMZO, ishonchli vaqt tamg‘asi, davlat validatsiyasi va ko‘p bosqichli tasdiqlash bu versiyaga kirmaydi.

## 5. Diagnostika va cheklovlar

| Holat | Amal |
|---|---|
| 403 yoki 404 | Editor/admin a’zoligi, egasi va UUID ni tekshiring. |
| 409 | Bo‘laklar yetishmayapti yoki natija tayyor emas. |
| 413 yoki 422 | Hajm, format va JSON maydonlarini tekshiring. |
| 429 | Bir daqiqa kuting. Proksi 8 MiB so‘rovni o‘tkazishi kerak. |
| 503 | Overlay, token uzunligi va RabbitMQ ni tekshiring. Publish uzilsa holat uploading ga qaytishi mumkin, shu id ga POST ni takrorlang. |
| queued yoki checking | dc logs document-worker rabbitmq clamav orqali navbat va antivirusni tekshiring. |
| failed | Holatdagi error va worker logidagi UUID ni solishtiring. Sababni tuzatib yangi ish oching. |

**Production oldidan** 32 MiB dan katta CSV antivirusdan o‘tmaydi. Uni faqat ishonchli test ma’lumotlari bilan ishlating. Yangi oqim eski fayl kvotasiga kirmaydi. Bucket lifecycle orqali tugallanmagan multipart va eski processing obyektlarini tozalashni sozlang. 10 GiB dastur chegarasi, yuklama sinovi bilan tasdiqlanmagan. Worker diskida manba, SQLite, vaqtinchalik XML va natija uchun joy kerak. RabbitMQ ga yuborish bilan holat yozuvi atomar emas. Worker uzilishlari va takroriy xabarlar uchun ishlab chiqarishdan oldin outbox, deduplikatsiya, qat’iy kvota, resurs limitlari va monitoringni sinang. Ichki API ni tashqariga chiqarmang.

Worker testlari uchun services/documents ichida Linux, DejaVu Sans va OpenSSL bilan `python -m pip install -r requirements-test.txt`, keyin `python -m unittest -v` bajaring. Testlarda S3 emulyatori va RabbitMQ/ClamAV o‘rnida test obyektlari ishlatiladi. Haqiqiy servislar uchun yuqoridagi CSV va Office amallarini alohida tekshiring.
