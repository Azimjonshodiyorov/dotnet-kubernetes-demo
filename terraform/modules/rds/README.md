# PostgreSQL uchun Amazon RDS

`identifier`, `vpc_id`, ikki AZ bo‘ylab `private_subnet_ids` va `client_security_group_id` bering. Standart baza `demo`, instansiya `db.t4g.medium`, port `5432`. RDS administrator parolini Secrets Manager’da boshqaradi. Modul parolni o‘qimaydi.

`endpoint` host va portni, `master_secret_arn` esa faqat administrator sirining manzilini qaytaradi. Migratsiyadan keyin ilova uchun cheklangan loginlardan hamda TLS sertifikatini tekshiruvchi ulanishdan foydalaning. API va Worker’ga administrator sirini bermang.

Avtomatik zaxira yetti kun saqlanadi. O‘chirish himoyasi standart holatda yoqilgan. Rejalashtirilgan o‘chirish uchun avval himoyani alohida o‘zgartiring. Yakuniy snapshot nomi `<identifier>-final` bo‘ladi. Shu nomdagi oldingi snapshot bilan to‘qnashuvni oldindan tekshiring.
