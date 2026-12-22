# ShopLite: Product Catalog & Orders

Training POC for the 4-week .NET Trainee Program (Trainee 1: Pankaj Gupta).
Micro-frontends + microservices: .NET 8, ASP.NET Core, EF Core + PostgreSQL, React 18 + TypeScript, Redis, .NET Aspire, Docker, GitHub Actions.

## Status

| Week | Theme | Demo | Status |
|---|---|---|---|
| 1 | Catalog API + EF Core/PostgreSQL + Orders (FastEndpoints) + unit tests | Thu 24 Dec 2026 | In progress |
| 2 | React + TS UI, RTK Query, end-to-end order flow | Thu 31 Dec 2026 | Not started |
| 3 | Microservices + YARP gateway, JWT, Redis, Aspire, Module Federation | Fri 8 Jan 2027 | Not started |
| 4 | OpenTelemetry, health checks, resilience, Docker Compose, CI | Fri 15 Jan 2027 | Not started |

## Docs

- [PRD](docs/PRD.md): what we build and why (user stories, acceptance criteria)
- [TRD](docs/TRD.md): how we build it (architecture, data model, APIs, decisions)
- [Task plan](docs/TASKS.md): day-by-day learn + build checklist

## Prerequisites

- .NET SDK 8 or later (with the .NET 8 runtime)
- Node.js LTS
- Docker Desktop
- Git + GitHub CLI

Run `./setup.ps1` once to check / install these.

## Run locally

```powershell
# 1. Local settings (once)
copy .env.example .env                       # set POSTGRES_PASSWORD inside .env
dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5433;Database=shoplite;Username=shoplite;Password=<same as .env>" --project src/ShopLite.Api

# 2. Start PostgreSQL
docker compose up -d postgres
docker compose ps                            # wait until STATUS shows "healthy"

# 3. Run the API (Development: applies migrations and seeds 5 categories + 50 products on startup)
dotnet run --project src/ShopLite.Api
```

- Swagger UI: http://localhost:5080/swagger
- Health: http://localhost:5080/health

Database changes (developers):

```powershell
dotnet ef migrations add <Name> --project src/ShopLite.Api --context CatalogDbContext --output-dir Catalog/Data/Migrations
dotnet ef database update --project src/ShopLite.Api --context CatalogDbContext
```

## Run tests

```bash
dotnet test
```

## Repository layout

```
src/        .NET services (Catalog, Orders, Gateway, AppHost)
tests/      unit + integration tests
frontend/   React shell + remotes (Vite)
docs/       PRD, TRD, task plan, demo scripts
```

## Working agreement

- `main` is protected; work in `feature/*` branches.
- One PR to `main` per week, raised by Thursday 6 PM (12 PM in holiday weeks).
- Conventional Commits (`feat:`, `fix:`, `test:`, `docs:`, `chore:`).
- AI-assisted parts are noted in each PR description.
