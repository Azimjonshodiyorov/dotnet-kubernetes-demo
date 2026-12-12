#!/usr/bin/env bash
set -euo pipefail
url="${1:-http://localhost:8080}"
curl --fail --retry 20 --retry-delay 3 --retry-all-errors "$url/health/ready"
curl --fail "$url/api/schools"
curl --fail "$url/metrics" >/dev/null
