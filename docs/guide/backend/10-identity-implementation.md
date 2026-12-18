# OIDC, JWT va ruxsatlar

[API sozlamalarida](../../../src/Demo.WebAPI/Authorization/IdentityExtensions.cs) `Identity__Enabled`, `Identity__Authority` va `Identity__Audience` ustuvor. Tegishli qiymat berilmasa, avvalgi `Auth__Authority` va `Auth__Audience` kalitlari ham ishlaydi. `Auth__LocalDemo` faqat Development muhitida va `Identity__Enabled` berilmaganda hisobga olinadi.

~~~mermaid
sequenceDiagram
 Browser->>API: GET /api/auth/config
 Browser->>Keycloak: Authorization Code va PKCE S256
 Keycloak-->>Browser: Code
 Browser->>Keycloak: Code va verifier
 Keycloak-->>Browser: Access token
 Browser->>API: Bearer
 API->>API: Imzo, issuer, audience, muddat va ruxsat
 API->>DB: Enterprise uchun a’zolik va tenant
 API-->>Browser: Natija, 401 yoki 403
~~~

PowerShell’da `./scripts/start.ps1 -Identity`. Linux’da `docker compose -f docker-compose.yml -f docker/optional/keycloak.compose.yaml up -d --build`. [Realm](../../../docker/optional/keycloak/realm.json) import bo‘lgach [Angular](http://localhost:4200) orqali `lab-admin` va `.env` dagi `KEYCLOAK_LAB_PASSWORD` bilan kiring. Keycloak boshqaruv hisobi uchun alohida `KEYCLOAK_ADMIN_USER` va `KEYCLOAK_ADMIN_PASSWORD` ishlatiladi. Lokal realm konteyner qayta yaratilsa qayta import qilinadi.

Brauzer issuer’i `http://localhost:8180/realms/demo`. Docker ichidagi API discovery uchun `Identity__MetadataAddress` orqali `keycloak:8080` ga ulanadi. Bu istisno faqat Development’da ishlaydi. Serverda `Identity__Authority` HTTPS issuer, `Identity__Audience` API identifikatori, `Identity__ClientId` public client, `Identity__Scope` odatda `openid profile email`. Callback va logout uchun ilovaning to‘liq originini oxiridagi `/` bilan yozing.

[API](../../../src/Demo.WebAPI/Authorization/IdentityExtensions.cs) `roles` va `realm_access.roles` dan ruxsatlarni oladi. Katalogni o‘qish va MCP uchun `schools.read`, yaratish uchun `schools.write`, V1 yozuvida `sub` talab etiladi. Enterprise `tenant_id` va `sub` ni [a’zolik](../../../src/Demo.Persistence/Features/Enterprise/EnterpriseStore.cs) bilan tekshiradi. Tenant atributini faqat provayder ma’muri o‘zgartirsin. OIDC foydalanuvchisining sub qiymati seed bilan mos kelmasa `403` qaytadi.

[Angular sessiyasi](../../../frontend/Demo.Angular/src/auth/auth-session.ts) tokenni joriy varaqda saqlaydi. Login konfiguratsiyasi olinmasa anonim rejimga o‘tmaydi. `401` sessiyani qayta ochishni, `403` rol yoki a’zolikni tekshirishni talab qiladi.
