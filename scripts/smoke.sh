#!/usr/bin/env bash
# End-to-end: health, write, read, metrics, outbox consumer.
set -euo pipefail
url="${1:-http://localhost:8080}"
curl --fail --retry 30 --retry-delay 2 --retry-all-errors "$url/health/ready"
name="Smoke-$(date +%s)"
curl --fail -H 'Content-Type: application/json' -d "{\"name\":\"$name\",\"region\":\"$name\"}" "$url/api/schools"
curl --fail "$url/api/schools" | grep -F "$name"
curl --fail "$url/metrics" >/dev/null
curl -fsS -H 'Content-Type: application/json' -d '{"text":"maktab"}' "$url/api/catalog/search" | grep -Fi maktab
for i in $(seq 1 40); do
  if curl -fsS "$url/api/catalog/notifications" | grep -Fq "$name" &&
     curl -fsS "$url/api/catalog/regions" | grep -Fq "$name"; then
    echo "Notification and ClickHouse projection delivered"
    exit 0
  fi
  sleep 2
done
echo "Delivery deadline exceeded for $name" >&2
exit 1
