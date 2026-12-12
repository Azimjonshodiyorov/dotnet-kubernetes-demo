# Kubernetes core: deployment, service, probes, network

[← Mundarija](../README.md)

## Nega kerak?
Replica va lifecycle boshqaruvi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Ingress --> Service --> Pods
 Config --> Pods
```

## Qanday ishlaydi?
Deployment desired replicas; Service stable DNS; readiness trafik; liveness restart; startup probe slow start. requests scheduler; limits throttling/OOM. PDB voluntary disruption.

## Yangi loyihada qanday qo'llanadi?
Kustomize base/overlay, namespace isolation; TLS ingress, NetworkPolicy CNI support; secret store; rolling update, maxUnavailable va surge.

## Qanday tekshiriladi?
kubectl kustomize; dry-run server; rollout status; pod kill va readiness test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../k8s/base/kustomization.yaml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
