#!/usr/bin/env bash
set -euo pipefail
umask 077
docker compose exec -T postgres pg_dump -U demo -d demo -Fc > "${1:-demo-backup.dump}"
