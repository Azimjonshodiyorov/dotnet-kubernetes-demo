# AWS uchun ixtiyoriy infratuzilma

Lokal Docker Compose va kind uchun Terraform shart emas. Asosiy konfiguratsiya har doim VPC, bitta NAT gateway, private endpoint bilan EKS va boshqariladigan node group yaratishni rejalashtiradi. AWS resurslari pullik. Barcha qo‘shimcha modullar dastlab o‘chiq.

| Sozlama | Resurs | Terraform natijasi |
|---|---|---|
| `enable_ecr` | [ECR](modules/ecr/README.md) orqali API, Worker va frontend registrlari | `ecr_repository_urls` |
| `enable_rds` | [RDS](modules/rds/README.md) orqali PostgreSQL 16, Multi-AZ, shifrlangan disk | `postgres_endpoint`, `postgres_master_secret_arn` |
| `enable_redis` | [ElastiCache](modules/redis/README.md) orqali Redis, TLS, ikkita tugun | `redis_primary_endpoint` |
| `enable_iam` | [IAM](modules/iam/README.md) orqali bitta EKS service account uchun Secrets Manager o‘qish roli | `secret_reader_role_arn` |

## Tayyorlash

Terraform 1.6+ bilan `terraform/` ichida ishlang. [terraform.tfvars.example](terraform.tfvars.example) asosida lokal `terraform.tfvars` tayyorlang. `region` va ikki xil AZ mos tushishi kerak. `name_prefix` faqat qo‘shimcha modullar nomlariga ta’sir qiladi. VPC va EKS uchun mavjud nomlar `demo` hamda `dotnet-demo`. Bir regiondagi boshqa muhit uchun shu nomlar, CIDR va state manzilini ham moslang.

```sh
terraform fmt -recursive -check
terraform init -backend=false
terraform validate
```

`init` modullar va provayderlarni yuklaydi. `validate` haqiqiy AWS ruxsatlari, regionda tanlangan instansiya mavjudligi yoki loyiha xarajatlarini tekshirmaydi. Har bir muhit uchun alohida, shifrlangan, kirishi va qulflanishi boshqariladigan masofaviy state tayyorlang. Backend konfiguratsiyasi loyihaga kiritilmagan. Infrastrukturani o‘zgartirishdan avval kerakli AWS hisobida backend bilan `terraform init` va `terraform plan` natijasini ko‘rib chiqing.

## Ilovaga ulash

1. `kubectl` ishlaydigan mashinadan private EKS endpoint’ga tarmoq yo‘lini ta’minlang. Registr uchun CI image manzillarini ECR URL’lariga moslang.
2. RDS va Redis xavfsizlik guruhlari mos portga faqat EKS node security group’dan kirishga ruxsat beradi. Alohida Pod security group ishlatilsa tegishli modulga `client_security_group_id` sifatida o‘sha guruhni bering.
3. PostgreSQL migratsiyalarini boshqaruv foydalanuvchisi bilan bajaring. API va Worker uchun alohida cheklangan loginlar yarating. Ulanish satrlarini Secrets Manager’da saqlang. Redis uchun `TF_VAR_redis_auth_token` ni maxfiy qiymatlar boshqaruvchisidan bering.
4. IAM roliga ilova sirlarining to‘liq ARN’larini kiriting. Kubernetes service account va SecretStore’ni shu rolga bog‘lang. External Secrets Operator o‘rnatilishi, Kubernetes manifestlarini qo‘llash, RabbitMQ, ClickHouse, ingress va DNS alohida boshqariladi.

Joriy katalogdagi `modules/vpc` va `modules/eks` ma’lumot uchun berilgan. Asosiy konfiguratsiya upstream modullarni `main.tf` dan bevosita ishlatadi.
