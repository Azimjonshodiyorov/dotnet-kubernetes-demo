#!/usr/bin/env bash
set -euo pipefail
: "${POSTGRES_CONNECTION:?Set external PostgreSQL connection string}"
: "${RABBITMQ_URI:?Set RabbitMQ URI}"
kubectl create namespace demo --dry-run=client -o yaml | kubectl apply -f -
kubectl -n demo create secret generic demo-secret --from-literal=ConnectionStrings__Postgres="$POSTGRES_CONNECTION" --from-literal=RabbitMQ__Uri="$RABBITMQ_URI" --from-literal=ConnectionStrings__Redis="${REDIS_CONNECTION:-}" --dry-run=client -o yaml | kubectl apply -f -
kubectl apply -k "k8s/overlays/${1:-development}"
kubectl -n demo rollout status deployment/api --timeout=180s
kubectl -n demo rollout status deployment/frontend --timeout=180s
kubectl -n demo rollout status deployment/worker --timeout=180s
