# Bounded Redis lab
```bash
docker compose -p enterprise-cache-lab -f labs/cache/compose.yaml up -d
docker compose -p enterprise-cache-lab -f labs/cache/compose.yaml exec redis redis-cli SET tenant:a:school:1 example EX 10
docker compose -p enterprise-cache-lab -f labs/cache/compose.yaml exec redis redis-cli TTL tenant:a:school:1
docker compose -p enterprise-cache-lab -f labs/cache/compose.yaml exec redis redis-cli INFO stats
docker compose -p enterprise-cache-lab -f labs/cache/compose.yaml down
```
Observe expiry, eviction and hits/misses. Local only, no credentials or production data. HybridCache/FusionCache integration and multi-node failover remain separate work.
