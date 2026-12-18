# Kubernetes core: deployment, service, probes, network

[← Mundarija](../README.md)

## Nega kerak?
Replica va lifecycle boshqaruvi.

## Vizual ishlash prinsipi
![Kubernetes topology](../../images/kubernetes.svg)

```mermaid
flowchart TB
  U[Client] --> I[Ingress Controller / TLS]
  subgraph K[Kubernetes namespace demo]
    I --> F[Frontend Service]
    F --> FP[Angular Pods]
    FP --> S[API Service]
    S --> A1[API Pod 1]
    S --> A2[API Pod 2]
    H[HPA] -. scales .-> A1
    H -. scales .-> A2
    C[ConfigMap / Secret] -. config .-> A1
    C -. config .-> A2
    C -. config .-> W[Worker Deployment]
  end
  A1 --> P[(External PostgreSQL / Redis)]
  A2 --> P
  W --> P
  W --> R[RabbitMQ]
```

| Manifest | Vazifasi |
|---|---|
| Deployment | Replica va rolling update |
| Service | Stable DNS va load distribution |
| HPA | CPU targetga qarab scaling |
| PDB | Voluntary disruptionni cheklash |
| ConfigMap | Maxfiy bo'lmagan config |
| Secret/ExternalSecret | Credential injection, secret store |
| Ingress | Domain routing va TLS |
| Certificate | cert-manager orqali sertifikat |
| NetworkPolicy | Pod trafik chegaralari |
| Kustomization | Base + overlay kompozitsiyasi |

## Qanday ishlaydi?
Deployment desired replicas; Service stable DNS; readiness trafik; liveness restart; startup probe slow start. requests scheduler; limits throttling/OOM. PDB voluntary disruption.

## Yangi loyihada qanday qo'llanadi?
Kustomize base/overlay, namespace isolation; TLS ingress, NetworkPolicy CNI support; secret store; rolling update, maxUnavailable va surge.

## Qanday tekshiriladi?
kubectl kustomize; dry-run server; rollout status; pod kill va readiness test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../k8s/base/kustomization.yaml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
