# k6 local load experiment
Run the existing isolated demo Compose locally, then install k6 from https://k6.io/ .
```bash
k6 run -e RATE=10 labs/performance/load.js
```
The target is hardcoded loopback and bounded at 100 RPS. A failed threshold exits nonzero. Record p95/p99, errors and dropped iterations alongside database pool metrics, CPU and GC. No claim about 100M-user capacity. For Pyroscope, Alloy, Beyla, VictoriaMetrics, SigNoz and Alertmanager, evaluate telemetry compatibility, cardinality, storage and overhead in independent deployments. For actual high load use an approved dedicated test environment and a separate reviewed workload.
