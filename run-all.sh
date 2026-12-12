#!/usr/bin/env bash
set -e

cd "$(dirname "$0")"

docker compose up -d db mailpit

for i in $(seq 1 30); do
  status=$(docker inspect --format '{{.State.Health.Status}}' riadnova-db 2>/dev/null || true)
  if [ "$status" = "healthy" ]; then
    break
  fi
  sleep 2
done

if [ "$status" != "healthy" ]; then
  echo "SQL Server is not healthy. Check: docker compose logs db"
  exit 1
fi

export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project src/RiadNova.Web --urls http://localhost:5080
