# PostgreSQL incident runbook
1. Check connections, active queries, blocking chains, disk/WAL and replica lag.
2. Use database/examples/performance.sql; inspect plan and transaction age.
3. Do not terminate sessions or fail over without ownership/impact review.
4. Escalate storage or replication failure to DBA. Verify fencing before promotion.
5. Restore backup into isolated environment and validate before replacing production.
6. Record RPO/RTO and remediation.
