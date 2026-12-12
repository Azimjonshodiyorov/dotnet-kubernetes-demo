# Logs, metrics, traces va alerting

[← Mundarija](../README.md)

## Nega kerak?
Tizimni kuzatish va muammoni tez aniqlash.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 API --> Prometheus --> Grafana
 API --> Collector --> Tempo --> Grafana
 Logs --> Loki --> Grafana
```

## Qanday ishlaydi?
RED rate/errors/duration; USE utilization/saturation/errors. Trace span/correlation. Structured logs, no credentials, cardinality budget. Alert SLO burn rate va actionable owner.

## Yangi loyihada qanday qo'llanadi?
Prometheus scrape; Grafana datasource; OTel OTLP; Loki log agent alohida. Dashboard p95, 5xx, RPS, saturation; alerts routing va runbook.

## Qanday tekshiriladi?
Generate requests, inspect trace, induce staging error, alert fire/recover.

## Repositorydagi amaliy manba
[Manbani ochish](../../../observability/prometheus/prometheus.yml). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
