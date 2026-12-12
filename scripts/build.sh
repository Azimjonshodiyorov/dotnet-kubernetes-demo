#!/usr/bin/env bash
set -euo pipefail
dotnet build Demo.sln -c Release
docker build -t demo-api:local -f docker/api.Dockerfile .
docker build -t demo-worker:local -f docker/worker.Dockerfile .
docker build -t demo-frontend:local -f docker/frontend.Dockerfile .
