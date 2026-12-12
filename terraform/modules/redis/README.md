# Redis uchun Amazon ElastiCache

`identifier`, `vpc_id`, ikki AZ bo‘ylab `private_subnet_ids`, `client_security_group_id` va maxfiy `auth_token` bering. Modul Redis 7.1 uchun asosiy tugun va replica, avtomatik failover hamda shifrlashni sozlaydi. Standart tugun turi `cache.t4g.small`.

Root modulda `TF_VAR_redis_auth_token` orqali 32–128 ta tasodifiy ASCII harf va raqamdan iborat token kiriting. `sensitive` qiymatni terminalda yashiradi, ammo Terraform state va saqlangan plan ichida token qolishi mumkin. Ularni shifrlang va kirishni cheklang.

Ilova uchun Secrets Manager’da `ConnectionStrings__Redis` qiymatini `<primary_endpoint>:6379,ssl=True,password=<token>` shaklida tayyorlang. `SET` strategiyasi eskisini bekor qiladi. Token yangilanishini ilova bilan muvofiqlashtiring.
