# Audit va Idempotency
RequestAuditMiddleware mutation request metadata yozadi. Bu best-effort operational audit; moliyaviy yoki yuridik auditni biznes transactionida yozish kerak. PII/body/token saqlanmadi. Audit retention va access role belgilang.

Idempotency table migration mavjud, lekin HTTP idempotency key enforcement hali ulanmagan. To'g'ri algorithm: authenticated actor + operation + key, canonical request hash, unique constraint, business mutation va response bir transactionda; duplicate hash mismatch 409, matching retry stored result. TTL cleanup va concurrent request test shart.
