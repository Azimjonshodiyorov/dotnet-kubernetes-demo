# Kubernetes bo‘yicha 25 ta mavzu va amaliy mashq

[Qo‘llanma](../README.md) · [Kubernetes asoslari](02-kubernetes.md) · [Klasterga joylash](../../deployment.md)

Mavzu nomlari va qisqa havolalar “25 Blogs to Learn 25 Kubernetes Concepts” ro‘yxatidan olingan. O‘ng ustundagi mashqlar ushbu repo uchun tuzilgan. Klaster bo‘lmasa, [API manifesti](../../../k8s/base/api/deployment.yaml) bilan 1, 2, 13, 17, 22 va 25-mashqlardan boshlang.

## 1–4. Klaster va holat boshqaruvi

```mermaid
flowchart TD
  A[kubectl yoki Argo CD] --> B[API server]
  B <--> C[(etcd)]
  D[Deployment va ReplicaSet controllerlari] <--> B
  E[Scheduler] <--> B
  F[Kubelet] <--> B
  F --> G[Container runtime]
  G --> H[API Pod]
```

| № | Maqola | Amaliy mashq |
|---|---|---|
| 1 | [Kubernetes Architecture](https://lnkd.in/gseEj3wD) | Deployment nusxalari 2 dan 3 ga oshsa, qaysi controller Pod yaratishi, scheduler qaysi node’ni tanlashi va kubelet qanday ish boshlashini diagrammada kuzating. |
| 2 | [Pod Lifecycle](https://lnkd.in/g2wRd2nh) | API Pod ishlayotgan bo‘lsa ham readiness tekshiruvi muvaffaqiyatsiz bo‘lishi mumkin. `/health/ready` va `/health/live` natijalari trafik hamda qayta ishga tushishga qanday ta’sir qilishini izohlang. |
| 3 | [etcd Setup](https://lnkd.in/gAuU-mzH) | Uch a’zoli etcd uchun kvorum ikki a’zo. Bir va ikki node yo‘qolganda yozish imkoniyatini tahlil qiling. Klaster holati va PostgreSQL ma’lumotlari uchun alohida tiklash rejasini yozing. |
| 4 | [etcd Locks](https://lnkd.in/gVPzqRYR) | Ikki worker bir ishga da’vo qilganda lease muddati tugashini chizing. Eski worker ishini davom ettirsa, natijani ikki marta yozishdan qanday himoyalanasiz? |

## 5–12. Pod va node xatolarini ajratish

Bash terminalida avval klaster kontekstini tekshiring. Buyruqlar demo namespace uchun. POD o‘rniga ro‘yxatdagi haqiqiy nomni yozing. Loglarni ulashishdan oldin maxfiy qiymatlarni olib tashlang.

```bash
kubectl config current-context
kubectl -n demo get pods -o wide
kubectl -n demo get events --sort-by=.metadata.creationTimestamp
POD='api-pod-nomi'
kubectl -n demo describe pod "$POD"
kubectl -n demo logs "$POD" -c api --previous --tail=80
```

`--previous` faqat oldingi konteyner nusxasi mavjud bo‘lsa ishlaydi. Konteyner hali boshlanmaganida Events bo‘limidan boshlang.

| № | Maqola | Birinchi tekshiruv |
|---|---|---|
| 5 | [CrashLoopBackOff](https://lnkd.in/gti5zP-y) | Qayta urinishlar orasidagi kutish oshmoqda. Last State, exit code, oldingi log va probe hodisalarini vaqt bo‘yicha solishtiring. |
| 6 | [OOMKilled](https://lnkd.in/geMExqYE) | Last State sababini tekshiring. Xotira limitini avvalgi sarf grafigi bilan taqqoslang. Faqat 137 kodi sababni aniq ko‘rsatmaydi. |
| 7 | [ImagePullBackOff](https://lnkd.in/gW8Q9c29) | Events orqali image topilmaganmi yoki registry ruxsat bermaganmi aniqlang. Render qilingan image nomini registry bilan solishtiring. |
| 8 | [CreateContainerConfigError](https://lnkd.in/gMrzm3WC) | API manifestidagi `demo-api-secret` va `demo-config` nomlari, namespace va talab etilgan kalitlarni tekshiring. Secret qiymatlarini chiqarmang. |
| 9 | [CreateContainerError](https://lnkd.in/gt5NhGnw) | Konteyner yaratish bosqichidagi runtime xabarini toping. Volume, mount yo‘li va fayl ruxsatlarini solishtiring. |
| 10 | [RunContainerError](https://lnkd.in/gwMJCApn) | Jarayonni ishga tushirish xabarini o‘qing. Entrypoint fayli mavjudligi, bajarish huquqi va image arxitekturasini tekshiring. |
| 11 | [Node Disk Pressure](https://lnkd.in/gjbFMQUA) | `kubectl describe node NODE` da DiskPressure va eviction hodisalarini ko‘ring. Disk baytlari, inode, image keshi va loglar sarfini ajrating. |
| 12 | [Node Not Ready](https://lnkd.in/gdH9SVuN) | `kubectl get nodes` va node Conditions orqali Ready=False bilan Unknown holatlarini farqlang. Oxirgi heartbeat va bir node’dagi boshqa Podlarni tekshiring. |

## 13–18. Uzluksiz ishlash va boshqaruv

| № | Maqola | Amaliy mashq |
|---|---|---|
| 13 | [Pod Disruption Budget](https://lnkd.in/gBYGnFjV) | [API PDB](../../../k8s/base/api/pdb.yaml) da `minAvailable: 1`. Ikki sog‘lom nusxadan biri ixtiyoriy chiqarilsa nechta qoladi? `kubectl -n demo get pdb` dagi ALLOWED DISRUPTIONS bilan solishtiring. |
| 14 | [RBAC](https://lnkd.in/g-Zn2FjJ) | `kubectl auth can-i get pods -n demo` va `kubectl auth can-i get pods/log -n demo` natijalarini solishtiring. Kuzatuvchi uchun zarur minimal huquqlarni yozing. |
| 15 | [DNS Optimization](https://lnkd.in/gXWMQ9Kq) | [Service](../../../k8s/base/api/service.yaml) nomini toping. Qisqa nom va to‘liq DNS nomi uchun qidiruv domenlari hamda DNS kechikishini solishtiring. |
| 16 | [Kubernetes Controller](https://lnkd.in/gKgeSxd5) | `kubectl -n demo get deploy,rs,pods` orqali istalgan va tayyor nusxalarni solishtiring. Pod yo‘qolganda ReplicaSet nima qilishini tushuntiring. |
| 17 | [pod.yaml Breakdown](https://lnkd.in/gVRYM78g) | API Deployment ichidagi `spec.template` ni toping. Label, container port, tmp volume, probe va resurslarni belgilang. Service selector qaysi labelga mos? |
| 18 | [Kubernetes Upgrades](https://lnkd.in/gCehVKVi) | `kubectl version` natijasi asosida maqsad versiya uchun API mosligi, add-onlar, backup, sinov klasteri va tiklash mezonlari ro‘yxatini tuzing. |

## 19–25. Masshtablash, yetkazish va xavfsizlik

| № | Maqola | Amaliy mashq |
|---|---|---|
| 19 | [KEDA vs Karpenter](https://lnkd.in/gNUYmAhf) | [ScaledObject](../../../k8s/optional/keda/scaledobject.yaml) dan target va triggerni toping. KEDA yuklamaga qarab Pod sonini boshqaradi. Podlar resurs yetishmasligi sababli Pending bo‘lsa, Karpenter mos node ajratishi mumkin. |
| 20 | [Operator vs Helm](https://lnkd.in/g6bpxWED) | [Helm qiymatlari](../../../helm/demo/values.yaml) bilan [ExternalSecret](../../../k8s/base/config/external-secret.yaml) ni solishtiring. Chart manifest yaratadi. Operator tashqi manbadagi o‘zgarishni kuzatib, holatni yangilaydi. |
| 21 | [Kubernetes Air Gap](https://lnkd.in/gHCBEevw) | Internetdan ajratilgan klaster uchun image digestlari, chartlar, ichki registry, sertifikatlar va yangilanishlarni olib kirish tartibini yozing. |
| 22 | [QoS Classes](https://lnkd.in/g7KEFR9G) | Barcha konteynerlardagi CPU va RAM requests/limits qiymatlarini ko‘rib, QoS sinfini taxmin qiling. `kubectl -n demo get pod "$POD" -o jsonpath='{.status.qosClass}'` bilan tekshiring. |
| 23 | [Kubernetes CI/CD](https://lnkd.in/gyDmRyp9) | [CI](../../../.github/workflows/ci.yml) va [yetkazish jarayoni](04-delivery.md) orqali testdan image va deploymentgacha bo‘lgan bosqichlarni ajrating. Qaysi bosqich klasterga ulanishi kerak? |
| 24 | [Deployment Strategies](https://lnkd.in/gp8S2SAe) | Rolling update, blue-green va canary variantlarini qo‘shimcha resurs, trafik ulushi va ortga qaytish bo‘yicha solishtiring. `kubectl -n demo rollout history deployment/api` bilan tarixni ko‘ring. |
| 25 | [Security Contexts](https://lnkd.in/gBKMPjeW) | API manifestida Pod va container darajasidagi securityContext maydonlarini ajrating. Fayl tizimi faqat o‘qish rejimida bo‘lganda /tmp uchun alohida mount nima sababdan kerak? |

## Yakuniy mashq

Yangi API versiyasi chiqqach, tayyor nusxalar kamaydi. Avval rollout tarixi va Pod hodisalarini toping. Image olinmagan bo‘lsa 7-mavzuga, konfiguratsiya yetishmasa 8-mavzuga, jarayon qayta boshlansa 5–6-mavzularga qayting. Barcha muammoli Podlar bir node’da bo‘lsa 11–12-mavzularni tekshiring. Xulosada kuzatilgan alomat, dalil, taxmin va tuzatishni qanday tekshirishni yozing.

[DevOps va Cloud yangiliklariga obuna](https://lnkd.in/gp9Uz3BE) · DevOps, Cloud, Kubernetes, IaC, GitOps, MLOps
