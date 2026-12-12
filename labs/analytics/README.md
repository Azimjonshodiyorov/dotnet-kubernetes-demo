# DuckDB analytics
Install reviewed DuckDB CLI, then run from repository root:
```bash
duckdb :memory: < labs/analytics/query.sql
```
Expected 10 rows of 10,000 synthetic events each. Compare PostgreSQL OLTP, ClickHouse OLAP and DuckDB local analytics workloads. Superset/Metabase integration, dbt, Flink, Airflow/Dagster, Trino, Iceberg and OpenMetadata are catalogued, not deployed.
