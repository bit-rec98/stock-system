#!/usr/bin/env bash
# Runs the backend tests against a throwaway SQL Server container (used by CI and locally).
# Extra arguments are passed to `dotnet test`. Requires Docker and openssl.
set -euo pipefail

# Keep in step with the image in docker-compose.yml.
image="mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04"
name="stock-test-sql-$$"
# Generated per run and never stored; the prefix satisfies SQL Server's complexity rule.
password="Aa1!$(openssl rand -hex 16)"

cleanup() { docker rm -f "$name" >/dev/null 2>&1 || true; }
trap cleanup EXIT

# Published on loopback only, on a free port chosen by Docker.
MSSQL_SA_PASSWORD="$password" docker run -d --name "$name" \
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD -p 127.0.0.1::1433 "$image" >/dev/null
port="$(docker port "$name" 1433/tcp | head -n 1 | sed 's/.*://')"

echo "Waiting for SQL Server..."
for attempt in $(seq 1 60); do
  if docker exec -e SQLCMDPASSWORD="$password" "$name" \
      /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -Q "SELECT 1" -b >/dev/null 2>&1; then
    break
  fi
  if [ "$attempt" -eq 60 ]; then
    echo "SQL Server did not become ready" >&2
    docker logs "$name" | tail -n 30 >&2
    exit 1
  fi
  sleep 2
done

cd "$(dirname "$0")/.."
TEST_SQL_CONNECTION="Server=127.0.0.1,$port;User Id=sa;Password=$password;TrustServerCertificate=True" \
  dotnet test "$@"
