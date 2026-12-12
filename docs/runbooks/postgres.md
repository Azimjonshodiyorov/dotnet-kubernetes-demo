# PostgreSQL ulanishi uzilsa yoki so‘rovlar sekinlashsa

## Dastlabki tekshiruv

Monitoring huquqi bor sessiyada [diagnostika SQL fayli](../../database/examples/performance.sql) boshidagi so‘rovlarni alohida bajaring. Oxiridagi `EXPLAIN ANALYZE` so‘rovni amalda bajaradi. Yuklama yuqori bo‘lsa, uni keyinga qoldiring.

| Belgi | Tekshiruv |
|---|---|
| Ulanish navbati o‘smoqda | [PgBouncer](../guide/data/07-pgbouncer-monitoring.md) navbatini PostgreSQL’dagi faol ulanishlar va limit bilan solishtiring. |
| So‘rov kutmoqda | `pg_stat_activity` orqali kutish sababi va tranzaksiya boshlangan vaqtni, `pg_blocking_pids(pid)` orqali to‘sib turgan sessiyalarni toping. |
| Disk to‘lmoqda yoki replika kechikmoqda | Bo‘sh joy, WAL arxivi va mavjud replikalar kechikishini tekshiring. WAL fayllarini qo‘lda o‘chirmang. |

Sessiyani uzishdan oldin egasi va tranzaksiyaga ta’sirini aniqlang. Disk yoki replikatsiya nosozligini baza administratoriga yetkazing. Replikani asosiy serverga aylantirishdan oldin eski serverga yozish to‘xtatilganini tasdiqlang.

## Tiklash

[Zaxira va PITR tartibi](../OPERATIONS-UZ.md) bo‘yicha nusxani ajratilgan muhitda tiklang. Jadval, oxirgi saqlangan yozuv va ilova so‘rovini tekshirgach, asosiy bazani almashtirish haqida qaror qiling. Tiklangan oxirgi ma’lumot vaqti va xizmat uzilishi davomiyligini RPO va RTO maqsadlari bilan solishtiring. Sabab va tuzatishni qayd eting.
