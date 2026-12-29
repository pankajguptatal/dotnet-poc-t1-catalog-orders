# Week 1 demo script (10 minutes): Mon 28 Dec 2026

Architecture and inventory: [architecture.md](architecture.md) (open it on GitHub before the call; the diagrams render there).

Ground rule 4: the running app from a clean clone, no slides. Rehearse once with a timer.

## Before the call (5 min, not part of the 10)
```powershell
git clone https://github.com/pankajguptatal/dotnet-poc-t1-catalog-orders.git demo-clone
cd demo-clone
git switch feature/week1-catalog-api
copy .env.example .env                    # set POSTGRES_PASSWORD
docker compose down -v                    # start from an empty database
docker compose up -d postgres
dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5433;Database=shoplite;Username=shoplite;Password=<.env value>" --project src/ShopLite.Api
dotnet build ShopLite.slnx
```
Have ready: psql command for product ids, this script, the TRD open on ADR-001/003/004.

## 0:00–1:00 · What it is
"ShopLite: catalog + orders. One API with two modules (Catalog in minimal APIs, Orders in
FastEndpoints), separate schemas and DbContexts so Week 3 can split them into services. Postgres in Docker."

## 1:00–2:30 · Start from zero
```powershell
dotnet run --project src/ShopLite.Api
```
- Point at the console: migrations creating `catalog` and `orders` schemas, seed inserting 50 products.
- Open http://localhost:5080/swagger: one document with Products, Categories, Orders.
- http://localhost:5080/health → Healthy (checks both DbContexts).

## 2:30–4:30 · Catalog
1. `GET /api/categories`: 5 categories with active-product counts (one SQL query, subquery count).
2. `GET /api/products?search=mou`: partial, case-insensitive (ILIKE + trigram index).
3. `GET /api/products?sort=-price&pageSize=5`: paging metadata (`totalCount`, `totalPages`).
4. `GET /api/products?pageSize=500&minPrice=900&maxPrice=100`: **400 listing both errors**.
5. `POST /api/products` with a bad body (`price: -5`, `sku: "a"`): 400 with all field errors.
6. Same with a valid body (`sku: "kb-demo-001"`): **201 + Location**, SKU upper-cased.
   Post it again: **409 duplicate_sku** ("the unique index is the race-free guarantee").

## 4:30–7:30 · Orders
Get ids: `docker exec -it shoplite-postgres psql -U shoplite -d shoplite -c "select id, sku, stock_quantity from catalog.products where sku in ('EL-KB-001','BK-CLEAN-001','EL-MOUSE-001');"`

1. `POST /api/orders` with `{ "items": [ { "productId": "<EL-MOUSE-001>", "quantity": 2 } ] }` → **201**:
   order number, status Pending, **price from Catalog** (client sent none).
2. Re-run the psql query: mouse stock dropped by 2.
3. `POST /api/orders` for `BK-CLEAN-001` (stock 0) → **409 insufficient_stock** with `shortages`.
4. Mixed order: mouse ×1 + Clean Code ×1 → **409**, and mouse stock is **unchanged** (all-or-nothing transaction).
5. `GET /api/orders` → my orders, newest first. `GET /api/orders/{id}` → lines with snapshots.
6. `POST /api/orders/{id}/cancel` → **200 Cancelled**; psql shows stock back. Cancel again → **409**.
7. `GET /api/orders/{random-guid}` → **404** (not 403, never reveal other users' orders).

## 7:30–8:30 · Tests
```powershell
dotnet test ShopLite.slnx
```
"Domain rules (Product, Order state machine), validators' helpers, and OrderService with fakes:
`PlaceOrder_WhenStockInsufficient_ReturnsConflict`, `PlaceOrder_UsesCatalogPrices_NotClientPrices`."

## 8:30–10:00 · Design choices (pick 2–3 if asked)
- **Overselling:** stock is reserved with an atomic `UPDATE ... WHERE stock_quantity >= qty`, inside one transaction for all lines.
- **Modules:** Orders talks to Catalog only through `ICatalogClient` (in-process now, HTTP in Week 3).
- **Compensation gap:** if saving the order fails we release stock; a crash in between is the known gap → outbox/saga later.
- **Minimal APIs vs FastEndpoints:** see `docs/fastendpoints-vs-minimal-apis.md`.
- **AI use:** see the PR's AI-assisted section; I can walk through any file.

## Highlights for the reviewer (have these ready)

**Problems solved, with proof you can show live:**
| Problem | How ShopLite solves it | Show |
|---|---|---|
| Overselling the last item | Atomic `UPDATE ... WHERE stock_quantity >= qty`, all lines in one transaction | Mixed order → 409, mouse stock unchanged in psql |
| Client tampering with prices | Request has no price; lines snapshot Catalog's price | `POST /api/orders` body vs response |
| Double stock release on double-cancel | Atomic `UPDATE ... WHERE status = 'Pending'` | Cancel twice → 200 then 409 |
| Duplicate SKU under concurrency | Unique index + catch 23505 → 409 | Post the same product twice |
| Wildcards in search text | `LikePattern` escapes `%`, `_`, `\` | `LikePatternTests` |
| Leaking other users' orders | Every query filters by current user; 404 not 403 | Random order id → 404 |
| Bad config discovered late | Options with `ValidateOnStart` | (explain) |
| Secrets in git | `.env` (ignored) + user-secrets | `git status` shows no `.env` |

**Lessons learned / surprises (reviewers like hearing these):**
1. FastEndpoints is **secure by default** (401 unless `AllowAnonymous()`); minimal APIs are open by default.
2. FastEndpoints POST with a request DTO expects a JSON body → **415** on a body-less cancel. Fixed with `EndpointWithoutRequest` + `Route<Guid>("id")`.
3. FastEndpoints validators are **singletons**; FluentValidation's assembly scan registered them as **scoped** → "cannot resolve scoped service from root provider". Fixed by filtering them out of the scan.
4. Swashbuckle can't see FastEndpoints → switched to **FastEndpoints.Swagger (NSwag)**, which documents both.
5. A local Windows PostgreSQL 18 was already on port 5432 → password errors against the wrong server. Docker Postgres moved to **5433**.
6. Npgsql rejects `DateTimeOffset` with a non-zero offset for `timestamptz` → all times via `TimeProvider.GetUtcNow()`.
7. Analyzer rule CA1716 rejected `Shared` and `Next` (VB keywords) → `Common`, `Generate()`.
8. Peer review: Vasantha asked for explicit index names → all 9 indexes named, no migration needed (`has-pending-model-changes` = none).

**Be upfront about (see architecture.md §9):** crash window between reserve and save (outbox/saga later),
no auth yet, InMemory test limits (integration tests in Week 3), T1.20 moved to Week 3.

**AI use (ground rule 6):** Claude drafted docs, notes and most code; I reviewed every file, ran and tested
everything, debugged the build/runtime issues above, and can explain any line. Log: `docs/ai-assisted.md`.
