# PostgreSQL lab
Run from repository root on an isolated Compose instance only (set local .env first).
```bash
docker compose -p enterprise-db-lab up -d postgres
docker compose -p enterprise-db-lab exec -T postgres psql -U demo -d demo -v ON_ERROR_STOP=1 < labs/database/experiment.sql
docker compose -p enterprise-db-lab down
```
Compare actual/estimated rows and buffers before/after indexing. Transaction is rolled back. For HypoPG, pg_partman, PostGIS, Timescale, Citus and others use their dedicated supported images/extensions; do not install all in the same cluster. No performance target is claimed.
