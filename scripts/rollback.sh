#!/usr/bin/env bash
set -euo pipefail
kubectl -n demo rollout undo deployment/"${1:-api}"
kubectl -n demo rollout status deployment/"${1:-api}"
