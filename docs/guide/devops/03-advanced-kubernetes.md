# KEDA, Cilium, Istio, MetalLB, Velero va policies

[← Mundarija](../README.md)

## Nega kerak?
Cluster ehtiyojiga mos optional platform kengaytmalari.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Ingress --> Mesh --> Service
 Queue --> KEDA --> Consumer
```

## Qanday ishlaydi?
KEDA queue scaling; Cilium CNI; Istio mTLS/traffic; MetalLB bare metal; Longhorn storage; Velero backup; Kyverno policies; Reloader config rollout; Chaos Mesh controlled testing.

## Yangi loyihada qanday qo'llanadi?
Har biri CRD/operator/version compatibility talab qiladi. Avval staging, audit mode va network/storage design. KEDA current combined publisher-consumerga scale-to-zero qilinmasin.

## Qanday tekshiriladi?
Operator health, policy audit, backup restore, controlled staging failure.

## Repositorydagi amaliy manba
[Manbani ochish](../../../k8s/optional/keda/scaledobject.yaml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
