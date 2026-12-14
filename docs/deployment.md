# Deployment

Target: a demo, hosted for free.

```
Browser ──► Vercel (static React build)
   │
   └─ HTTPS + Bearer JWT ──► Render (API container) ──TLS──► Neon (PostgreSQL)
```

Vercel (or Netlify) hosts only the frontend: it cannot run a long-lived ASP.NET Core process.

> **Verification status:** the API image was run locally against PostgreSQL 18. The steps on Neon, Render and Vercel below have not been executed. Free-tier limits were read from the providers' pages on 2026-12-14 and can change.

Deploy from the `main` branch, so merge the release pull request first. Create the database, then the API, then the frontend.

## 1. Database: Neon

Free plan: no card, no expiry, 1 GB per project, 100 compute-hours per month, sleeps after 5 minutes without use.

1. Create a project with PostgreSQL 18, in the region closest to where the API will run.
2. In the SQL editor, create a dedicated role that owns only the application database. Run the statements **one at a time** (`CREATE DATABASE` cannot run inside a transaction):
   ```sql
   CREATE ROLE stock_app LOGIN PASSWORD '<random password, e.g. openssl rand -hex 24>';
   GRANT stock_app TO CURRENT_USER;
   CREATE DATABASE stock_system OWNER stock_app;
   ```
   Neon notes that passwords set with SQL can be recorded in query statistics; resetting the role's password afterwards with the Neon CLI (`neon roles reset-password stock_app`) avoids that.
3. Build the connection string. Use the **direct** host (without `-pooler` in its name), because the API applies migrations at startup:
   `Host=<endpoint>.<region>.aws.neon.tech;Database=stock_system;Username=stock_app;Password=<password>;SSL Mode=VerifyFull;Channel Binding=Require`

Neon shows a `postgresql://...` URL; the API needs the `key=value` form above.

## 2. API: Render

1. New **Web Service** from this repository: branch `main`, root directory `backend`, runtime **Docker**, instance type **Free**, health check path `/health`.
2. Environment variables (secrets only here, never in the repository):

   | Variable | Value |
   |---|---|
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `DB_CONNECTION_STRING` | the Neon string above |
   | `JWT_KEY` | random, 32+ characters (`openssl rand -base64 48`) |
   | `JWT_ISSUER`, `JWT_AUDIENCE` | `StockSystem`, `StockSystemUsers` |
   | `ADMIN_EMAIL`, `ADMIN_PASSWORD` | initial admin (8+ characters with upper, lower and digit; choose a strong one) |
   | `SEED_SAMPLE_DATA` | `true` for demo data, otherwise `false` |
   | `AllowedHosts` | the API host name only, e.g. `your-api.onrender.com` |
   | `CORS_ORIGINS` | the frontend URL; set it after step 3 |

3. Render sets `PORT`; the container listens on it. The logs should end with `Database migrated and seeded` and `Stock System API is ready`. On the very first start one `__EFMigrationsHistory` error is expected.

Free services sleep after 15 minutes without traffic and take about a minute to wake. There are 750 free instance hours per month and no persistent disk (none is needed).

## 3. Frontend: Vercel

1. Import the repository with **root directory `frontend`**; `frontend/vercel.json` provides the build settings, the single-page-app fallback and headers. Set the production branch to `main`. The Node version comes from `package.json`.
2. Add the environment variable `VITE_API_BASE_URL` = `https://your-api.onrender.com` (no trailing path; the app adds `/api`). `VITE_` variables are public and baked in at build time: never put secrets in them, and redeploy after changing one.
3. Back in Render, set `CORS_ORIGINS` to the exact Vercel URL (no trailing slash) and redeploy the API.

Netlify works too: `netlify.toml` is already configured; set the same `VITE_API_BASE_URL`.

## 4. Smoke test

1. `GET https://<api>/health` returns `{"status":"ok"}`.
2. Open the frontend and sign in with `ADMIN_EMAIL`.
3. Create a Staff user; sign in as that user: products are visible; delete and category/supplier editing are not.
4. Create and edit a product; export PDF and Excel.
5. `GET https://<api>/api/products` without a token returns `401`.
6. Rate limiting: after ten quick failed logins from one network you should get `429`; a login from a different network (for example mobile data) should still work. If it is blocked too, the API is seeing Render's proxy address instead of the visitor's.

## Troubleshooting

| Symptom | Cause |
|---|---|
| `400 Invalid Hostname`, or the health check fails with status 400 | `AllowedHosts` does not include the host name the request used |
| Browser shows CORS errors | `CORS_ORIGINS` must equal the frontend origin exactly |
| First request after a while is very slow | The free API and database were asleep |

## Rollback

Frontend: promote a previous deployment in Vercel. API: roll back to the previous deploy in Render. Migrations are forward-only; to undo a schema change, ship a new migration. Take a backup (`pg_dump`) before releasing a migration that changes existing data.

## Local production-like run

`docker compose --profile api up -d --build` builds the same Dockerfile and runs it against the local PostgreSQL container.
