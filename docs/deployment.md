# Serverga o‘rnatish va qaytarish

## Muhitni tayyorlash

[Docker Compose](START-UZ.md) lokal mashq uchun. Kubernetes’da API, Worker va frontend joylashadi. PostgreSQL, RabbitMQ, OIDC va tanlangan Redis, ClickHouse, S3 hamda OTLP xizmatlari klasterdan ko‘rinishi kerak. [Terraform](../terraform/README.md) VPC/EKS va ixtiyoriy AWS modullarini beradi. RabbitMQ, ClickHouse va OIDC provayderini alohida tayyorlang.

1. [Migratsiyalarni](database/ARCHITECTURE-UZ.md) tartib bilan boshqaruv loginida bajaring. Birinchi tenant, quota va provayderdagi haqiqiy `sub` bilan administratorni bitta tranzaksiyada yarating. Laboratoriya seedini serverga qo‘llamang.
2. `demo` namespace’ni yarating. Har bir muhit uchun alohida klaster yoki namespace tanlang. Barcha namunaviy overlay’lar `demo` nomidan foydalanadi.
3. Quyidagi ikkita Secret’ni yarating. [ExternalSecret namunasi](../k8s/base/config/external-secret.yaml) uchun External Secrets Operator, `demo-store` va `demo/api`, `demo/worker` yozuvlari kerak. Operator ishlatilmasa maxfiy qiymatlarni muhitning sirlar boshqaruvi orqali taqdim eting.
4. Frontend uchun OIDC callback va logout URL’ini HTTPS origin bilan ro‘yxatdan o‘tkazing. [Token va rollar](guide/backend/10-identity-implementation.md). Klasterdagi development overlay ham autentifikatsiyani talab qiladi.

| Secret | Majburiy kalitlar | Qo‘shimcha |
|---|---|---|
| `demo-api-secret` | `ConnectionStrings__Postgres`, `ConnectionStrings__Enterprise`, `Identity__Authority`, `Identity__Audience` | `Identity__ClientId`, `Identity__Scope`, `ConnectionStrings__Redis`, `Redis__KeyPrefix`, `Storage__Bucket`, `Storage__Region` |
| `demo-worker-secret` | `ConnectionStrings__Postgres`, `RabbitMQ__Uri`, jobs yoqilganda `ConnectionStrings__EnterpriseJobs` | `RabbitMQ__Queue`, [xabarnoma sozlamalari](guide/integration/06-notification-dispatch.md) |
| Ikkalasida alohida | Har jarayonga o‘z DB logini | `Analytics__Url`, `Analytics__User`, `Analytics__Password`, `OTEL_EXPORTER_OTLP_ENDPOINT` |

Enterprise API logini `enterprise_api`, fon ishchisi `enterprise_jobs` roliga a’zo bo‘ladi. API loginiga jadval egaligi yoki RLS’ni chetlab o‘tish huquqini bermang. Oddiy katalog alohida `public` jadvallarini ishlatadi. Worker outbox va analitika uchun kerakli grantlarni alohida oladi. Secret qiymati yangilanganda muhit o‘zgaruvchilarini qayta o‘qish uchun tegishli podlarni yangilang.

## Manifestlarni klastersiz ko‘rish

Repo ildizida Git Bash orqali bajaring. `--render` faqat YAML chiqaradi.

~~~bash
bash scripts/deploy.sh development --render
REGISTRY_PREFIX=registry.example.org/team/project IMAGE_TAG=staging-1 bash scripts/deploy.sh staging --render
REGISTRY_PREFIX=registry.example.org/team/project IMAGE_TAG=0123456789abcdef0123456789abcdef01234567 INGRESS_HOST=app.example.org bash scripts/deploy.sh production --render
helm lint helm/demo
helm template demo helm/demo --namespace demo
~~~

Development’da `bash scripts/build.sh` uchta lokal image yaratadi. kind ishlatilsa `kind load docker-image demo-api:local demo-worker:local demo-frontend:local` bajaring. Staging va production uchun registry yo‘lini va oldindan chop etilgan image tegini bering. Production to‘liq 40 belgili commit SHA, haqiqiy `INGRESS_HOST`, `demo-tls`, ingress controller va metrics-server kutadi. HPA API’ni 2–10 pod oralig‘ida boshqaradi, PDB ixtiyoriy uzilishda kamida bitta nusxani saqlashni so‘raydi.

## O‘rnatish usullari

- **Kustomize.** `KUBE_CONTEXT` ni maqsad klasteriga belgilang. [Deploy skripti](../scripts/deploy.sh) `--render` siz avval serverda dry-run qiladi, keyin manifestlarni qo‘llaydi va uch deployment’ni kutadi. Production uchun yuqoridagi namuna qiymatlarini real muhitga almashtiring.
- **Helm.** [values.yaml](../helm/demo/values.yaml) dan muhit fayli yarating. `api.image`, `worker.image`, `frontend.image`, ikkita `secretName` va private registry uchun `imagePullSecrets` ni belgilang. `helm upgrade --install demo helm/demo -n demo -f values.staging.yaml --wait`. Chart Deployment va Service’larni beradi. Ingress, TLS, HPA va PDB alohida. `worker.enabled=false` bo‘lsa xabarlar yig‘ilib qoladi.
- **Argo CD.** [Application](../argocd/application.yaml) ichida repo, revision, overlay va cluster manzilini almashtiring. Registry image’larini Git’dagi overlay’da saqlang. Bitta deployment’ni bir vaqtda qo‘lda va GitOps orqali boshqarmang.

## Yetkazish va ortga qaytarish

[CI](../.github/workflows/ci.yml) .NET, Angular, Compose va smoke tekshiruvlarini bajaradi. Asl repodagi `publish.yml` qo‘lda ishga tushganda GHCR’ga uch image yozadi va digestlarni Cosign bilan imzolaydi. `supply-chain.yml` Trivy va CycloneDX uchun. Yangi shablonda deployment workflowlarini alohida ko‘chiring. GitHub Environment uchun `KUBE_CONFIG` secret, `KUBE_CONTEXT` va `REGISTRY_PREFIX` variables, production uchun `INGRESS_HOST` ham kerak. Runner private klasterga ulana olishi shart.

~~~bash
kubectl --context "$KUBE_CONTEXT" -n demo get pods,svc
kubectl --context "$KUBE_CONTEXT" -n demo logs deployment/api --tail=50
kubectl --context "$KUBE_CONTEXT" -n demo rollout history deployment/api
kubectl --context "$KUBE_CONTEXT" -n demo rollout undo deployment/api
kubectl --context "$KUBE_CONTEXT" -n demo rollout status deployment/api
~~~

Rollbackdan avval eski image yangi sxemani o‘qiy olishini tekshiring. GitOps’da Git revision’ni, Helm’da release’ni qaytaring. Pod rollback bazani qaytarmaydi. [Tiklash tartibi](OPERATIONS-UZ.md) va [diagnostika](troubleshooting.md).
