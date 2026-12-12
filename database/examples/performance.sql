-- Read-only diagnostics. Run with suitable monitoring permissions.
SELECT pid, state, wait_event_type, wait_event, now()-query_start AS elapsed
FROM pg_stat_activity WHERE state='active' AND pid<>pg_backend_pid();
SELECT pid,pg_blocking_pids(pid) AS blockers FROM pg_stat_activity
WHERE cardinality(pg_blocking_pids(pid))>0;
SELECT relname,n_live_tup,n_dead_tup,last_autovacuum FROM pg_stat_user_tables ORDER BY n_dead_tup DESC;
SELECT relname,indexrelname,idx_scan FROM pg_stat_user_indexes ORDER BY idx_scan;
EXPLAIN (ANALYZE,BUFFERS) SELECT * FROM schools WHERE region='Tashkent';
-- Optional pg_stat_statements after extension and preload configured:
-- SELECT query,calls,total_exec_time,mean_exec_time FROM pg_stat_statements ORDER BY total_exec_time DESC LIMIT 20;
