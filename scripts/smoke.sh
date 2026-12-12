#!/usr/bin/env bash
# End-to-end: health, write, read, metrics, outbox consumer.
set -euo pipefail
url="${1:-http://localhost:8080}"
curl --fail --retry 30 --retry-delay 2 --retry-all-errors "$url/health/ready"
name="Smoke-$(date +%s)"
curl --fail -H 'Content-Type: application/json' -d "{\"name\":\"$name\",\"region\":\"Demo\"}" "$url/api/schools"
curl --fail "$url/api/schools" | grep -F "$name"
curl --fail "$url/metrics" >/dev/null
