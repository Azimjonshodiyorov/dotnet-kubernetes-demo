# EKS uchun IAM roli (IRSA)

`role_name`, EKS `oidc_provider_arn`, `service_account` va `secret_arns` ni kiriting. Trust policy faqat berilgan namespace, service account va `sts.amazonaws.com` auditoriyasini qabul qiladi.

`secret_arns` ichida ilova sirining olti belgili qo‘shimchasi bilan to‘liq Secrets Manager ARN’i talab qilinadi. Rol faqat `DescribeSecret` va `GetSecretValue` huquqlarini oladi. Maxsus KMS kaliti ishlatilsa shu kalit uchun `kms:Decrypt` huquqini alohida sozlang.

`role_arn` qiymatini Kubernetes service account’ning `eks.amazonaws.com/role-arn` annotatsiyasiga kiriting. External Secrets Operator ishlatilsa, SecretStore yoki ClusterSecretStore ichida shu service account’ni tanlang. Modul Kubernetes obyektlarini yaratmaydi.
