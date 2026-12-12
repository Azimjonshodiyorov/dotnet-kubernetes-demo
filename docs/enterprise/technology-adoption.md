# Technology adoption matrix

All requested tools are catalogued below. Sample means an artifact or lab exists, not a passed integration. Select alternatives through ADR; do not install everything in one deployment. Review supported versions, license, cost, operational ownership and threat model before adoption.

## Advanced PostgreSQL & Database Engineering

| Technology | Purpose | Status |
|---|---|---|
| [CloudNativePG](https://cloudnative-pg.io/) | Kubernetes PostgreSQL operator | sample |
| [Patroni](https://github.com/patroni/patroni) | VM yoki bare-metal PostgreSQL failover | planned |
| [pgBackRest](https://pgbackrest.org/) | Backup, restore, PITR | planned |
| [pgroll](https://pgroll.com/) | Parallel schema versions, expand-contract | planned |
| [Atlas](https://atlasgo.io/) | Schema diff va migration policy | planned |
| [Debezium](https://debezium.io/) | WAL CDC va Kafka Connect | sample |
| [pgwatch](https://github.com/cybertec-postgresql/pgwatch) | PostgreSQL monitoring | planned |
| [HypoPG](https://github.com/HypoPG/hypopg) | Hypothetical indexes | planned |
| [pg_partman](https://github.com/pgpartman/pg_partman) | Partition maintenance | planned |
| [Citus](https://github.com/citusdata/citus) | Distributed PostgreSQL | planned |
| [TimescaleDB](https://github.com/timescale/timescaledb) | Time-series storage | planned |
| [ParadeDB](https://github.com/paradedb/paradedb) | Full-text search | planned |
| [PostGIS](https://postgis.net/) | Spatial queries | planned |
| [pgTAP](https://pgtap.org/) | SQL tests | planned |
| [pg_cron](https://github.com/citusdata/pg_cron) | DB scheduled jobs | planned |

## Kubernetes & Advanced DevOps

| Technology | Purpose | Status |
|---|---|---|
| [Cilium](https://cilium.io/) | eBPF networking va security | planned |
| [Hubble](https://github.com/cilium/hubble) | Network flow visibility | planned |
| [Istio](https://istio.io/) | Service mesh, mTLS | planned |
| [Gateway API](https://gateway-api.sigs.k8s.io/) | Gateway va HTTPRoute | planned |
| [KEDA](https://keda.sh/) | Queue-based scaling | existing-sample |
| [Argo Rollouts](https://argoproj.github.io/argo-rollouts/) | Canary, blue-green | sample |
| [Argo Workflows](https://argoproj.github.io/workflows/) | Batch workflow | planned |
| [Kyverno](https://kyverno.io/) | Admission policies | existing-sample |
| [Velero](https://velero.io/) | Cluster backup | planned |
| [Longhorn](https://longhorn.io/) | Distributed volumes | planned |
| [MetalLB](https://metallb.io/) | Bare-metal load balancer | existing-sample |
| [Crossplane](https://www.crossplane.io/) | Infrastructure APIs | planned |
| [Karpenter](https://karpenter.sh/) | Node provisioning | planned |
| [KubeVirt](https://kubevirt.io/) | Virtual machines on Kubernetes | planned |
| [Chaos Mesh](https://chaos-mesh.org/) | Failure injection | planned |

## Monitoring & Performance

| Technology | Purpose | Status |
|---|---|---|
| [Grafana Pyroscope](https://grafana.com/oss/pyroscope/) | Continuous profiling | planned |
| [Grafana Alloy](https://grafana.com/oss/alloy-opentelemetry-collector/) | Telemetry collection | planned |
| [Grafana Beyla](https://grafana.com/oss/beyla-ebpf/) | eBPF observability | planned |
| [VictoriaMetrics](https://victoriametrics.com/) | Metrics storage | planned |
| [SigNoz](https://signoz.io/) | APM alternative | planned |
| [Alertmanager](https://prometheus.io/docs/alerting/latest/alertmanager/) | Alert routing | planned |
| [Sentry](https://sentry.io/) | Application error tracking | planned |
| [BenchmarkDotNet](https://benchmarkdotnet.org/) | Microbenchmarks | planned |
| [NBomber](https://nbomber.com/) | .NET load tests | planned |
| [dotnet-monitor](https://github.com/dotnet/dotnet-monitor) | Runtime diagnostics | planned |
| [k6](https://k6.io/) | Arrival-rate load testing | sample |

## Enterprise Security

| Technology | Purpose | Status |
|---|---|---|
| [OpenFGA](https://openfga.dev/) | Relationship-based authorization | sample |
| [SpiceDB](https://authzed.com/spicedb) | ReBAC alternative | planned |
| [OPA](https://www.openpolicyagent.org/) | Policy decisions | sample |
| [OpenBao](https://openbao.org/) | Secrets management | planned |
| [SPIFFE / SPIRE](https://spiffe.io/) | Workload identity | planned |
| [cert-manager](https://cert-manager.io/) | TLS certificates | existing-sample |
| [Trivy](https://trivy.dev/) | Vulnerability scanning | planned |
| [Cosign](https://docs.sigstore.dev/) | Image signing | planned |
| [Falco](https://falco.org/) | Runtime threat detection | planned |
| [Infisical](https://infisical.com/) | Secrets alternative | planned |

## Data Engineering & BI

| Technology | Purpose | Status |
|---|---|---|
| [Apache Kafka](https://kafka.apache.org/) | Durable event streaming | sample |
| [Redpanda](https://redpanda.com/) | Kafka-compatible alternative | planned |
| [NATS JetStream](https://nats.io/) | Persistent messaging | planned |
| [Apache Flink](https://flink.apache.org/) | Stream processing | planned |
| [Apache Airflow](https://airflow.apache.org/) | Pipeline scheduling | planned |
| [Dagster](https://dagster.io/) | Data asset orchestration | planned |
| [DuckDB](https://duckdb.org/) | Local analytics | sample |
| [dbt](https://www.getdbt.com/) | SQL transformations | planned |
| [Apache Superset](https://superset.apache.org/) | BI dashboards | planned |
| [Metabase](https://www.metabase.com/) | BI alternative | planned |
| [Trino](https://trino.io/) | Federated SQL | planned |
| [Apache Iceberg](https://iceberg.apache.org/) | Lakehouse table format | planned |
| [OpenMetadata](https://open-metadata.org/) | Lineage and governance | planned |

## AI Engineering & Code Generation

| Technology | Purpose | Status |
|---|---|---|
| [Serena MCP](https://github.com/oraios/serena) | Semantic code navigation | planned |
| [Roslyn](https://github.com/dotnet/roslyn) | C# semantic analysis | planned |
| [Scriban](https://github.com/scriban/scriban) | Deterministic templates | planned |
| [Tree-sitter](https://tree-sitter.github.io/) | Multi-language parsing | planned |
| [ast-grep](https://ast-grep.github.io/) | Structural search | planned |
| [Sourcegraph SCIP](https://github.com/sourcegraph/scip) | Code navigation index | planned |
| [Backstage](https://backstage.io/) | Internal developer portal | planned |
| [Semantic Kernel](https://github.com/microsoft/semantic-kernel) | AI integration | planned |
| [Qdrant](https://qdrant.tech/) | Vector search | planned |
| [Langfuse](https://langfuse.com/) | AI tracing and evals | planned |
| [Promptfoo](https://www.promptfoo.dev/) | Prompt regression testing | planned |
| [Stryker.NET](https://stryker-mutator.io/) | Mutation testing | planned |
| [ArchUnitNET](https://github.com/TNG/ArchUnitNET) | Architecture testing | planned |
| [Pact](https://pact.io/) | Contract testing | planned |

## Backend & Integration

| Technology | Purpose | Status |
|---|---|---|
| [Aspire](https://aspire.dev/) | Local orchestration | planned |
| [Testcontainers](https://testcontainers.com/) | Real dependency tests | existing-sample |
| [YARP](https://github.com/dotnet/yarp) | API gateway | planned |
| [Polly](https://www.pollydocs.org/) | Resilience | planned |
| [HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid) | Two-level cache | planned |
| [Wolverine](https://wolverinefx.net/) | Transactional messaging | planned |
| [Dapr](https://dapr.io/) | Distributed building blocks | planned |
| [Temporal](https://temporal.io/) | Durable workflows | planned |
| [gRPC](https://grpc.io/) | Binary RPC | planned |
| [FusionCache](https://github.com/ZiggyCreatures/FusionCache) | Resilient cache | planned |
| [OpenFeature](https://openfeature.dev/) | Feature flags | planned |
| [Kiota](https://learn.microsoft.com/openapi/kiota/) | API client generation | planned |
| [TypeSpec](https://typespec.io/) | API contracts | planned |

## Mutually overlapping choices
- CloudNativePG for Kubernetes, Patroni for suitable VM deployments; not two operators managing one DB.
- Cilium with Hubble; Istio only if L7 mesh requirements justify it. Choose Gateway implementation compatible with chosen CNI.
- Kafka or Redpanda for equivalent event-stream use cases; NATS/RabbitMQ for other delivery semantics. Do not duplicate every event across brokers.
- OpenFGA or SpiceDB; OPA for complementary policy evaluation. OpenBao or Infisical for secrets.
- Superset or Metabase for BI. Airflow or Dagster for orchestration. Choose Pyroscope, Alloy and other tools against the actual existing telemetry pipeline.
- Prefer existing pgvector before adding Qdrant unless benchmarks justify another datastore.

## 15 priority bundles
- Aspire
- Roslyn
- Scriban
- Debezium
- Apache Kafka
- CloudNativePG
- pgroll
- Cilium
- Hubble
- Argo Rollouts
- Grafana Pyroscope
- OpenFGA
- OpenBao
- Testcontainers
- Stryker.NET
- k6
- Chaos Mesh
- Apache Superset
