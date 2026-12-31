# Local development

## Requirements

| Tool | Version | Notes |
|---|---|---|
| .NET SDK | 10.x | Pinned in `backend/global.json` (the project targets `net10.0`, long-term support) |
| Node.js | 24 (LTS) | Pinned in `frontend/.nvmrc`; `nvm use` picks it up |
| Docker | with the daemon running | Runs PostgreSQL |

## 1. Environment file

```bash
cp .env.example .env
```

Edit `.env` in the repository root and replace every `<placeholder>`:

| Variable | Purpose |
|---|---|
| `POSTGRES_PASSWORD` | Administrator password of the local PostgreSQL container. |
| `APP_DB_PASSWORD` | Password for the `stock_app` role the API uses. Must also appear in `DB_CONNECTION_STRING`. Use random values without `;` or quotes (`openssl rand -hex 24`). |
| `DB_CONNECTION_STRING` | Connection string used when the API runs on your machine (`Host=localhost;Port=5432;Database=stock_system;...`). |
| `JWT_KEY` | Random secret, at least 32 characters (`openssl rand -base64 48`). The API refuses to start otherwise. |
| `JWT_ISSUER`, `JWT_AUDIENCE` | Token issuer and audience (any consistent values). |
| `JWT_EXPIRATION_HOURS` | Token lifetime, default 8. |
| `CORS_ORIGINS` | Comma-separated exact frontend origins. |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | Initial admin, created on first start if it does not exist. |
| `DEMO_ADMIN_EMAIL`, `DEMO_ADMIN_PASSWORD`, `DEMO_STAFF_EMAIL`, `DEMO_STAFF_PASSWORD` | Optional shared demo accounts (Admin and/or Staff; each needs both values). Created or reset at every start. Their email and password cannot be changed and failed sign-ins never lock them. To list them on the sign-in page, set the matching `VITE_DEMO_*` variables in the frontend build. The credentials are public, so use throwaway values. |
| `SEED_SAMPLE_DATA` | `true` loads demo categories, suppliers and products into an empty database. |

`.env` is git-ignored. Never commit it. The API finds it by searching the working directory and its parents; Docker Compose reads it from the repository root.

## 2. Database

```bash
docker compose up -d db
```

Starts PostgreSQL on `127.0.0.1:5432`. On first start (empty volume) `db/init.sh` creates the `stock_app` role and the `stock_system` database it owns. The data lives in the `pgdata` Docker volume; `docker compose down -v` deletes it. Changing `APP_DB_PASSWORD` later has no effect on an existing volume.

To look at the data: `docker compose exec db psql -U postgres -d stock_system` (then `\dt` lists the tables).

## 3. API

```bash
cd backend
dotnet run --project src/StockSystem.API
```

Listens on `http://localhost:5000`; Swagger is at `/swagger` in Development. On start it applies migrations, creates the roles and the admin, and logs `Database migrated and seeded`.

To run the API in a container instead (production-like): `docker compose --profile api up -d --build`.

## 4. Frontend

```bash
cd frontend
cp .env.example .env     # leave VITE_API_BASE_URL empty: Vite proxies /api to localhost:5000
npm install
npm run dev              # http://localhost:5173
```

## Tests and checks

```bash
cd backend  && dotnet test
cd frontend && npm run lint && npm run build && npm test
```

By default the backend tests run the real API pipeline against an in-memory database and need no Docker. CI runs them against a real PostgreSQL; to do the same locally (Docker required):

```bash
backend/scripts/test-on-postgres.sh
```

## Database migrations

After changing entities or the model configuration, from `backend/`:

```bash
dotnet tool restore   # installs the pinned dotnet-ef
dotnet ef migrations add <Name> \
  --project src/StockSystem.Infrastructure \
  --startup-project src/StockSystem.Infrastructure \
  --output-dir Data/Migrations
```

Review the generated migration before committing. It is applied automatically at startup.

## Troubleshooting

| Symptom | Cause |
|---|---|
| API exits with `JWT_KEY must be set and at least 32 bytes long` | `.env` missing or not found; set the variable |
| API exits with a database connection error | Database not running, or the password in `DB_CONNECTION_STRING` differs from the one used when the volume was created. Check `docker compose ps` and `docker compose logs db` |
| `port is already allocated` for 5432 | Another PostgreSQL is running on your machine; stop it or change the published port in `docker-compose.yml` and `DB_CONNECTION_STRING` |
| First start logs `Failed executing DbCommand ... __EFMigrationsHistory` | Expected once: Entity Framework looks for its history table before creating it |
| Browser shows CORS errors | `CORS_ORIGINS` must contain the exact origin (scheme, host and port) of the frontend |
| `400 Invalid Hostname` | `AllowedHosts` in `appsettings.json` is `localhost`; set the `AllowedHosts` environment variable when the API is served under another host name |
| Login always fails after several attempts | The account is locked for 15 minutes |
