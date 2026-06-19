# Selora

Managed static shop website generator — admin-controlled platform for creating, previewing, and publishing multi-page shop websites.

## Stack

- **Backend:** .NET 10 Web API, EF Core 10, PostgreSQL 16
- **Admin:** Angular 21, PrimeNG
- **Storage (planned):** Cloudflare R2
- **Local DB:** Docker Compose (PostgreSQL)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/)
- [pnpm](https://pnpm.io/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL)

## Quick start

### 1. Start PostgreSQL

```bash
docker compose up -d
```

PostgreSQL runs on **port 5433** (not 5432) to avoid conflicting with a local PostgreSQL installation on Windows.

### 2. Run API

```bash
dotnet run --project src/Selora.Api
```

API runs at `http://localhost:5253`. OpenAPI spec at `/openapi/v1.json` in Development.

On first run, migrations apply automatically and seed data is created:

- **Admin:** `admin@selora.local` / `ChangeMe123!`
- **Themes:** Modern Retail, Minimal Shop, Premium Fashion (all with template files)

See [`deploy/DEPLOYMENT.md`](deploy/DEPLOYMENT.md) for production setup.

### 3. Run Admin Panel

```bash
cd src/admin
pnpm install
pnpm start
```

Admin runs at `http://localhost:4200`.

## Project structure

```text
selora/
  src/
    Selora.Api/           # Web API + auth
    Selora.Core/          # Entities, DTOs, constants
    Selora.Infrastructure/# EF Core, migrations, seeding
    admin/                # Angular 21 admin panel
  themes/                 # Scriban theme templates (modern-retail + _shared partials)
  builds/                 # Generated static sites (local preview, gitignored)
  docker-compose.yml
  .env.example
```

## Development phases

| Phase | Status | Description |
|-------|--------|-------------|
| Phase 0 | Complete | Foundation: auth, DB, admin shell |
| Phase 1A | Complete | Shop CRUD + theme selection |
| Phase 1B | Complete | Pages, products, media |
| Phase 1C | Complete | Scriban SSG + Modern Retail theme |
| Phase 1D | Complete | Preview/publish pipeline (deploy tab, background jobs) |
| Phase 1E | Complete | Minimal Shop + Premium Fashion themes |
| Phase 1F | Complete | Production deployment configs (R2, Docker, Cloudflare Worker) |

## Configuration

Copy `.env.example` to `.env` for Docker Compose variables. API settings are in `src/Selora.Api/appsettings.json`:

- `ConnectionStrings:DefaultConnection` — PostgreSQL
- `Jwt:*` — JWT signing settings
- `AdminBootstrap:*` — First admin user (seeded once)
- `Cors:AllowedOrigins` — Angular dev URL

## Default login

```text
Email:    admin@selora.local
Password: ChangeMe123!
```

Change these in production via `AdminBootstrap` settings and environment variables.
