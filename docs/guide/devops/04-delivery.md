# CI/CD, Helm, Argo CD va Terraform

[← Mundarija](../README.md)

## Nega kerak?
Takrorlanadigan build, delivery va infra.

## Vizual ishlash prinsipi
![Delivery pipeline](../../images/cicd.svg)

```mermaid
flowchart LR
  DEV[Developer] --> PUSH[Git push / PR]
  PUSH --> CI[CI build + tests]
  CI --> SMOKE[Compose smoke]
  SMOKE --> REVIEW[Review]
  REVIEW -->|Alohida publish| REG[Registry image]
  REG --> CD[Manual CD workflow]
  CD --> STAGE[Target cluster]
  GIT[Git desired state] --> ARGO[Argo CD manual sync]
  ARGO --> STAGE
```

## Qanday ishlaydi?
CI build/test; immutable image; CD approval and rollback. Argo CD desired state; Helm parametrli chart, Kustomize patch. Terraform plan/state/lock; secret state ichida bo'lishi mumkin.

## Yangi loyihada qanday qo'llanadi?
GitHub environment secrets, least privilege, OIDC afzal. Registry publish alohida; real infra apply cost review. Helm va Kustomize bir workloadni birga boshqarmasin.

## Qanday tekshiriladi?
CI green, manifest render, staging rollout, rollback, terraform validate/plan.

## Repositorydagi amaliy manba
[Manbani ochish](../../../.github/workflows/ci.yml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
