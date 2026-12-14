#!/usr/bin/env bash
# Runs the backend tests against a throwaway PostgreSQL container (used by CI and locally).
# Extra arguments are passed to `dotnet test`. Requires Docker and openssl.
set -euo pipefail

# Keep in step with the image in docker-compose.yml.
image="postgres:18.7-alpine3.25"
name="stock-test-db-$$"
# Generated per run and never stored.
password="$(openssl rand -hex 16)"

cleanup() { docker rm -f -v "$name" >/dev/null 2>&1 || true; }
trap cleanup EXIT

# Published on loopback only, on a free port chosen by Docker.
POSTGRES_PASSWORD="$password" docker run -d --name "$name" \
  -e POSTGRES_PASSWORD -p 127.0.0.1::5432 "$image" >/dev/null
port="$(docker port "$name" 5432/tcp | head -n 1 | sed 's/.*://')"

echo "Waiting for PostgreSQL..."
for attempt in $(seq 1 60); do
  # Over TCP: the temporary server used during first-time setup only listens on a socket.
  if docker exec "$name" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1; then
    break
  fi
  if [ "$attempt" -eq 60 ]; then
    echo "PostgreSQL did not become ready" >&2
    docker logs "$name" | tail -n 30 >&2
    exit 1
  fi
  sleep 1
done

cd "$(dirname "$0")/.."
TEST_DB_CONNECTION="Host=127.0.0.1;Port=$port;Username=postgres;Password=$password" \
  dotnet test "$@"
