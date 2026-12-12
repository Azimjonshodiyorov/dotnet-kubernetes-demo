# API sekinlashsa yoki 5xx qaytarsa

Grafana’da xatolar ulushi va javob vaqtini oxirgi deploy vaqti bilan solishtiring. Qaysi endpointlar va foydalanuvchilar ta’sirlanganini, xizmat darajasi maqsadi (SLO) buzilgan vaqtni yozing.

## Sababni aniqlash

Kubernetes’da avval kontekst va namespace’ni tekshiring. Buyruqlar Kustomize’dagi `demo` muhiti uchun.

~~~bash
kubectl config current-context
kubectl -n demo get pods
kubectl -n demo rollout status deployment/api --timeout=30s
kubectl -n demo logs deployment/api --since=15m
~~~

1. Javobdagi `traceId` orqali tegishli logni toping. Token, cookie va ulanish satrlarini hisobotga qo‘shmang.
2. `/health/live` ishlasa-yu, `/health/ready` 503 qaytarsa, [PostgreSQL](postgres.md) va PgBouncer ulanishlarini tekshiring.
3. Readiness muvaffaqiyatli bo‘lsa ham, xato bergan amal qaysi servisga murojaat qilganini tekshiring. Redis va RabbitMQ holatini alohida ko‘ring.

## Tiklanishni tasdiqlash

Xato yangi versiyadan boshlangan bo‘lsa, avval eski versiya joriy sxema bilan ishlashini tekshiring. [Rollback tartibi](../deployment.md) bo‘yicha qaror qiling. Migratsiyani avtomatik ortga qaytarmang.

Ta’sirlangan so‘rovni xavfsiz takrorlang. Xatolar ulushi va javob vaqti odatiy darajaga qaytganini kuzating. Lokal anonim muhitda `bash scripts/smoke.sh` sinov yozuvi yaratadi. Hodisa vaqti, sabab va yechimni qayd eting.
