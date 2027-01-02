# ShopLite: Product Catalog & Orders

Training POC for the 4-week .NET Trainee Program (Trainee 1: Pankaj Gupta).
Micro-frontends + microservices: .NET 10, ASP.NET Core, EF Core + PostgreSQL, React 18 + TypeScript, Redis, .NET Aspire, Docker, GitHub Actions.

## Status

| Week | Theme | Demo | Status |
|---|---|---|---|
| 1 | Catalog API + EF Core/PostgreSQL + Orders (FastEndpoints) + unit tests | Thu 24 Dec 2026 | Merged ([PR #1](https://github.com/pankajguptatal/dotnet-poc-t1-catalog-orders/pull/1)) |
| 2 | React + TS UI, RTK Query, end-to-end order flow | Thu 31 Dec 2026 | In progress |
| 3 | Microservices + YARP gateway, JWT, Redis, Aspire, Module Federation | Fri 8 Jan 2027 | Not started |
| 4 | OpenTelemetry, health checks, resilience, Docker Compose, CI | Fri 15 Jan 2027 | Not started |

## Docs

- [PRD](docs/PRD.md): what we build and why (user stories, acceptance criteria)
- [TRD](docs/TRD.md): how we build it (architecture, data model, APIs, decisions)
- [Week 2 learning notes](docs/notes/w2-0-start-here.md): React and front-end basics for backend developers, using this app
- [Task plan](docs/TASKS.md): day-by-day learn + build checklist
- [Week 1 review](docs/review-week-1.md): reviewer questions, answers and latency measurements
- [Choosing an API framework](docs/fastendpoints-vs-minimal-apis.md): minimal APIs, FastEndpoints, controllers and others
- [Week 2 demo script](docs/demo-week-2.md)
- [Claude cost](docs/claude-cost.md): daily and weekly AI cost, updated automatically

## Prerequisites

- .NET SDK 10 or later (with the .NET 10 runtime)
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

# 3. Run the API (Development: applies migrations and seeds 5 categories + 2,050 products on startup)
dotnet run --project src/ShopLite.Api
```

- Swagger UI: http://localhost:5080/swagger (OpenAPI JSON: `/swagger/v1/swagger.json`)
- Health: http://localhost:5080/health

Then start the UI in a second terminal:

```powershell
cd frontend/shop-web
npm install
npm run dev                                  # http://localhost:5173 (forwards /api to the API on 5080)
```

After changing the API, run `npm run codegen` (with the API running) to generate the typed client again.

### What it looks like

| Search and add to cart | Not enough stock at checkout |
|---|---|
| ![Product list with search results](docs/images/week2-products.png) | ![Checkout naming the product that is short](docs/images/week2-not-enough-stock.png) |

![My orders](docs/images/week2-my-orders.png)

### Endpoints (Week 1)

| Method | Route | What |
|---|---|---|
| GET | `/api/products?search&categoryId&minPrice&maxPrice&sort&page&pageSize` | Search, filter, sort, page |
| GET | `/api/products/{id}` | Product details |
| POST | `/api/products` | Create product (400 validation, 409 duplicate SKU) |
| GET | `/api/categories` | Categories with product counts |
| POST | `/api/orders` | Place order (404 unknown product, 409 insufficient stock) |
| GET | `/api/orders` | My orders, newest first |
| GET | `/api/orders/{id}` | One of my orders |
| POST | `/api/orders/{id}/cancel` | Cancel a Pending order (stock is released) |

Database changes (developers):

```powershell
# Catalog module
dotnet ef migrations add <Name> --project src/ShopLite.Api --context CatalogDbContext --output-dir Catalog/Data/Migrations
# Orders module
dotnet ef migrations add <Name> --project src/ShopLite.Api --context OrdersDbContext --output-dir Orders/Data/Migrations
# apply (also happens automatically on startup in Development)
dotnet ef database update --project src/ShopLite.Api --context CatalogDbContext
dotnet ef database update --project src/ShopLite.Api --context OrdersDbContext
```

## Run tests

```powershell
dotnet test                                  # API
cd frontend/shop-web
npm test                                     # UI (needs no API or database)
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
