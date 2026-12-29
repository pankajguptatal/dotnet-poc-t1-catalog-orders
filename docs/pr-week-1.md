# PR: Week 1: Catalog + Orders API

<!-- Copy this into the GitHub PR description. -->

## What
Week 1 backend for ShopLite: Catalog API (minimal APIs) and Orders API (FastEndpoints) on PostgreSQL,
with migrations, seed data and unit tests. Tasks T1.03–T1.30 in `docs/TASKS.md`.

- Catalog: `GET /api/products` (search, category/price filters, sort, paging), `GET /api/products/{id}`,
  `POST /api/products` (validation, 409 duplicate SKU), `GET /api/categories` (with counts)
- Orders: `POST /api/orders`, `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders/{id}/cancel`
- Postgres 16 in Docker; EF Core 10 migrations: `InitialCatalog`, `AddProductNameTrigramIndex`, `AddProductSkuTrigramIndex`, `InitialOrders`

## Why / design notes
- **Modular monolith** (ADR-001): Catalog and Orders have separate schemas, DbContexts and migration
  history; Orders reaches Catalog only through `ICatalogClient`, ready for the Week 3 split.
- **No overselling:** stock reserved with an atomic conditional UPDATE, all lines in one transaction.
  Order cancel uses the same pattern so stock is released exactly once.
- **Prices never from the client:** order lines snapshot name + price from Catalog's reservation.
- **Compensation:** stock released if saving the order fails. Known gap (crash in between) noted in ADR-004.
- **Validation in three layers:** FluentValidation (400, all errors) → entity invariants → DB constraints/unique index.
- **Errors:** ProblemDetails everywhere with `traceId`; FastEndpoints configured to match the Catalog shape.
- **Swagger:** switched to FastEndpoints.Swagger (NSwag) because Swashbuckle can't see FastEndpoints.
- **Moved to Week 3:** product PUT/DELETE with optimistic concurrency (T1.20, a "should have").

## How to run / test
```powershell
copy .env.example .env      # set POSTGRES_PASSWORD
docker compose up -d postgres
dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5433;Database=shoplite;Username=shoplite;Password=<.env value>" --project src/ShopLite.Api
dotnet run --project src/ShopLite.Api     # migrates + seeds; Swagger at http://localhost:5080/swagger
dotnet test ShopLite.slnx
```

## Screenshots
<!-- Add: Swagger overview, a 409 insufficient_stock response, dotnet test summary, psql \dt -->

## AI-assisted parts
Claude (AI assistant) drafted the planning docs, learning notes and most of the code; I reviewed every
file, ran and tested it, fixed build/config issues, and can explain each line. Details per day and
file: `docs/ai-assisted.md`.

## Checklist
- [ ] Builds with no warnings (`dotnet build`)
- [ ] Tests added and passing (`dotnet test`)
- [ ] README run steps updated
- [ ] No secrets or client data committed (`.env` and user-secrets are not in the repo)
- [ ] Trainee Tracker updated (status + PR link)
- [ ] Peer review requested (Vasantha)
