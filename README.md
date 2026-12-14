# Stock System

Inventory management for a hardware store: products, categories, suppliers, low-stock alerts and PDF/Excel reports. This is a demo project.

- **Backend:** .NET 10 Web API (Clean Architecture), EF Core, PostgreSQL, JWT authentication.
- **Frontend:** React 18, TypeScript, Vite, Material UI, Redux Toolkit (RTK Query).

## Features

- JWT login with two roles: **Admin** (full access, creates users) and **Staff** (views everything, creates and edits products, cannot delete or change categories/suppliers/users).
- Product CRUD with search, category/supplier/price/stock filters, sorting and server-side pagination.
- Categories and suppliers management (Admin).
- Low-stock dashboard and PDF/Excel exports that honor the active filters.
- Admins see all users in a paginated, searchable list (role, status, last sign-in).
- Every user can change their own password and email (current password required).
- Account lockout and login rate limiting.

There is **no public registration**: only an Admin can create users (Users page).

## Quick start (Linux, macOS or Windows)

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), Node.js 24 (see `frontend/.nvmrc`), Docker (running).

```bash
cp .env.example .env              # then edit: replace every <placeholder>
docker compose up -d db           # PostgreSQL + least-privilege app role
cd backend && dotnet run --project src/StockSystem.API   # http://localhost:5000 (Swagger at /swagger)
cd frontend && cp .env.example .env && npm install && npm run dev   # http://localhost:5173
```

Sign in with the `ADMIN_EMAIL` / `ADMIN_PASSWORD` you put in `.env`. The first start applies the database migrations and creates that admin; `SEED_SAMPLE_DATA=true` also loads demo data.

Details: [docs/local-development.md](docs/local-development.md).

## Checks

```bash
(cd backend  && dotnet test)                # fast, in-memory database
backend/scripts/test-on-postgres.sh         # same tests on a real PostgreSQL (Docker)
(cd frontend && npm run lint && npm run build && npm test)
```

## Documentation

| Document | Content |
|---|---|
| [docs/local-development.md](docs/local-development.md) | Setup, environment variables, troubleshooting |
| [docs/architecture.md](docs/architecture.md) | Layers, authentication/authorization model, data |
| [docs/api.md](docs/api.md) | Endpoints, roles, error format |
| [docs/deployment.md](docs/deployment.md) | Vercel/Netlify frontend, Render API, Neon database |

## Project structure

```
backend/
  src/StockSystem.Domain/          entities, roles, repository interfaces
  src/StockSystem.Application/     DTOs, validators, mapping, service interfaces
  src/StockSystem.Infrastructure/  EF Core, migrations, repositories, services
  src/StockSystem.API/             controllers, authentication, middleware
  tests/StockSystem.Tests/         integration tests (in-memory database)
frontend/                          React app
db/init.sh                         creates the local database and app role
docker-compose.yml                 local PostgreSQL (and optional API container)
```
