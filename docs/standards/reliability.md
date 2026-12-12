# Reliability and SRE
```mermaid
flowchart LR
 Client --> API --> Dependencies
 API --> Telemetry --> SLO --> Alert --> Runbook
```
Define measurable SLI (successful requests/eligible requests), target SLO and error budget. Example 99.9% availability over 30 days is a proposed target, not observed performance.
- RED: rate, errors, duration; USE: utilization, saturation, errors.
- Trace propagation: W3C trace context; structured logs with trace ID; avoid PII and high-cardinality labels.
- Set end-to-end latency budget; use bounded retries only for safe operations, circuit breaker, concurrency limits and cancellation.
- Outbox + idempotent consumer; monitor oldest unsent event, backlog and dead letters.
- DB: pool budget, locks, replica lag, disk/WAL, restore drill and agreed RPO/RTO.
- Alert on customer impact with owner/runbook; test alerts and recovery in staging.
- Current telemetry examples are not a verified SLO or operational deployment.
Source: https://opentelemetry.io/docs/