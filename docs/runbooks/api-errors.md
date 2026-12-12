# API 5xx / latency runbook
1. Confirm scope and SLO impact in Grafana; compare deployment time and error rate.
2. Check kubectl -n demo get pods and rollout status; inspect API logs by traceId.
3. Check DB readiness, pool saturation, Redis and broker connectivity. Never copy tokens into logs.
4. If regression correlates with deployment, evaluate compatible rollback; do not undo schema blindly.
5. Confirm recovery using smoke test and monitoring. Record timeline and root cause.
