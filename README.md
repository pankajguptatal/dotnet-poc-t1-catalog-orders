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

> Filled in as each week lands. Must work from a clean clone.

```bash
# Week 1 (planned)
docker compose up -d postgres
dotnet ef database update --project src/Catalog.Api
dotnet run --project src/Catalog.Api
# Swagger: https://localhost:<port>/swagger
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
