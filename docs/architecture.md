# Architecture

## Overview

```
Browser (React SPA) ──HTTPS, Bearer JWT──► ASP.NET Core API ──► PostgreSQL
```

The frontend is a static build. It calls the API at `VITE_API_BASE_URL` (or through the Vite dev proxy locally).

## Backend layers (`backend/src`)

| Project | Responsibility | Depends on |
|---|---|---|
| `StockSystem.Domain` | Entities, `Roles`, repository and unit-of-work interfaces | none |
| `StockSystem.Application` | DTOs, FluentValidation validators, entity/DTO mapping, service interfaces, `Result<T>` | Domain |
| `StockSystem.Infrastructure` | EF Core `ApplicationDbContext`, migrations, repositories, services (products, categories, suppliers, auth, PDF/Excel export), seeding | Application, Domain |
| `StockSystem.API` | Controllers, JWT configuration, authorization policies, validation filter, rate limiting, security headers, composition root (`Program.cs`) | Application, Infrastructure |

Business logic lives in the services. Controllers translate HTTP to service calls. DTOs are used at the API boundary; entities are never returned.

## Request pipeline (`Program.cs`)

forwarded headers → operation logging → (Development: Swagger / Production: HSTS + generic exception handler) → security headers → CORS → rate limiter → authentication → authorization → controllers. `ValidationFilter` runs the FluentValidation validator for each action argument and answers `400` with a `ValidationProblemDetails` body.

## Operation logging

`UseOperationLogging` (`StockSystem.API/Logging`) writes one line per request for every endpoint:

```
Products.Create: POST /api/products -> 201 in 35 ms (user <id>, role Admin, request <request id>)
```

- Successful requests are Information, client errors Warning, server errors Error. Health probes and CORS preflights are Debug, so they are hidden in production.
- Bodies, query strings, headers, tokens and email addresses are never logged. The client address appears only for `401` and `429` responses.
- Every response carries the request id in `X-Request-Id`.
- Requests rejected before the pipeline (a host name not in `AllowedHosts`) are not recorded.

## Authentication and authorization

- **Login:** `POST /api/auth/login` returns a signed JWT (HS256; issuer, audience, lifetime and signature are validated, 1 minute clock skew). Passwords are hashed by ASP.NET Identity. After 5 failed attempts an account is locked for 15 minutes; locked and unknown accounts return the same message as a wrong password.
- **Roles and policies:**

  | Policy | Roles | Used for |
  |---|---|---|
  | `StaffOrAdmin` | Admin, Staff | Class-level default on products, categories and suppliers controllers (all reads) |
  | `AdminOnly` | Admin | User creation and the user list, product deletion, category and supplier create/update/delete |

  Staff can also create and update products and export reports.
- **Users:** only an Admin can create users (`POST /api/auth/register`), choosing `Admin` or `Staff`. Role changes and account disabling take effect when the token expires (`JWT_EXPIRATION_HOURS`, default 8), because the role is carried in the token.
- **Own email:** a signed-in user can change their email with `POST /api/auth/change-email`, confirming the current password. Email and user name are updated together and a new token is issued.
- **Demo accounts (optional):** `DEMO_ADMIN_*` / `DEMO_STAFF_*` create shared accounts for showcasing the app. Their credentials are public, so they are reconciled at every start (role, password, active, unlocked), their email and password cannot be changed, and failed sign-ins do not lock them (the sign-in rate limit still applies). They cannot share the initial admin's email.
- **Frontend:** hides controls the role cannot use (`useIsAdmin`). This is convenience only; the API enforces every rule. The token is kept in `localStorage`.

## Data

PostgreSQL via EF Core (Npgsql). The schema is managed by migrations in `StockSystem.Infrastructure/Data/Migrations` and applied at API startup. Startup also ensures the roles exist, creates the initial admin from environment variables, and optionally loads demo data (`SEED_SAMPLE_DATA`). Failure of any of these stops the API.

PostgreSQL compares text case-sensitively. SKUs and category names are unique regardless of case (a unique index on `lower(...)`, plus the service checks), and searches lower-case both sides.

Main tables: `Products` (unique `SKU`), `Categories` (unique name), `Suppliers`, plus the ASP.NET Identity tables.

## Configuration

All configuration comes from environment variables (or a git-ignored `.env` for local runs). See [local-development.md](local-development.md).
