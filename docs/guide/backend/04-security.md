# Authentication, Authorization, RBAC va ABAC

[← Mundarija](../README.md)

## Nega kerak?
Foydalanuvchi kimligi va resursga ruxsatni tekshiradi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Client --> IdP --> Token --> API --> Policy --> Resource
```

## Qanday ishlaydi?
OIDC identity uchun, OAuth2 delegated access uchun. API issuer/audience/signature/expiry tekshiradi. RBAC role, ABAC tenant/resource attributes. JWT ichida maxfiy ma'lumot saqlamang. Object-level authorization majburiy.

## Yangi loyihada qanday qo'llanadi?
Keycloak yoki Entra ID kabi IdP tanlang. API AddAuthentication().AddJwtBearer(...) va AddAuthorization policy. Authorization default deny; public endpoint aniq AllowAnonymous. Refresh token rotation IdPda. Demo API auth hali ulanmagan.

## Qanday tekshiriladi?
401, 403, boshqa tenant ID, expired/wrong audience token, privilege escalation negative tests.

## Repositorydagi amaliy manba
[Manbani ochish](../../../database/examples/enterprise_schema.sql). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
