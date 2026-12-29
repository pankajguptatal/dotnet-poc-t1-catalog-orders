# ShopLite: Task Plan (4 weeks)

Day-by-day backlog for the training program. Each day = ~6 hours: **Learn** (time-boxed) then
**Build**. Tick boxes as you go and commit this file with your work, so the mentor can see progress.

- Story IDs (US-xx) → [PRD.md](PRD.md). Design details → [TRD.md](TRD.md).
- Task IDs: `T<week>.<number>`. Use them in commits: `feat(orders): place order endpoint (T1.21, US-08)`.
- Estimates are in hours. If a task takes 2× its estimate, or you are stuck > 2 h, post in team chat and mark **Blocked** in the Trainee Tracker (ground rule 7).
- **Definition of done** for every build task: code builds with no warnings, tests for it pass, it is reachable in Swagger/UI, committed on the feature branch.

## Calendar

| Week | Mon | Tue | Wed | Thu | Fri |
|---|---|---|---|---|---|
| 1 | 21 Dec | 22 Dec | 23 Dec | 24 Dec: **PR 12 PM, demo PM** | 25 Dec holiday |
| 2 | 28 Dec | 29 Dec | 30 Dec | 31 Dec: **PR 12 PM, demo PM** | 1 Jan holiday |
| 3 | 4 Jan | 5 Jan | 6 Jan | 7 Jan: **PR 6 PM** | 8 Jan: polish AM, **demo** |
| 4 | 11 Jan | 12 Jan | 13 Jan | 14 Jan: **final PR 6 PM** | 15 Jan: polish AM, **final demo** |

**Every week, Thursday:** review Vasantha's PR (3+ useful comments: naming, layering, tests, security), update the Trainee Tracker (status + PR link).

---

## Week 0: Head start (done before 21 Dec)

- [x] T0.01 Create repo, PR template, `.editorconfig`, `.gitignore`, README skeleton, `CLAUDE.md`
- [x] T0.02 Tools: .NET SDK + .NET 10 runtime, Node, Docker, gh, `dotnet-ef`
- [x] T0.03 Push repo, create `feature/week1-catalog-api`
- [x] T0.04 Write PRD, TRD, TASKS (this file); commit to the feature branch
- [ ] T0.05 Mentor + Vasantha added as collaborators; ask mentor PRD §7 open questions (repo org, Pub/Sub stretch)

---

## Week 1: Backend foundation (API + DB + tests)

**Demo must show:** API running in Swagger, DB migrations, 3+ unit tests, README run steps.
**Branch:** `feature/week1-catalog-api` → PR to `main` by **Thu 24 Dec 12 PM**.

### Mon 21 Dec: C# refresh, ASP.NET Core essentials, solution skeleton

**Learn (2.5 h)**
- [ ] T1.01 C# self-check, **max 1 h**: records, `with`, pattern matching (`switch` expressions, property/list patterns), nullable reference types, async/await + `CancellationToken`, LINQ, primary constructors. Write 10 small snippets in a scratch console app; keep only notes, not the app.
- [ ] T1.02 ASP.NET Core essentials (1.5 h): DI lifetimes (singleton/scoped/transient and captive dependency), middleware order, options pattern (`IOptions` vs `IOptionsSnapshot` vs `IOptionsMonitor`), logging, `appsettings.{Environment}.json`.

**Build (3.5 h)**
- [x] T1.03 Solution `ShopLite.slnx`/`.sln`; projects `src/ShopLite.Api`, `tests/ShopLite.UnitTests` (MSTest) (0.5 h)
- [x] T1.04 `Directory.Packages.props` (central package versions); add EF Core, Npgsql, FluentValidation, Swashbuckle, FastEndpoints, NSubstitute (0.5 h)
- [x] T1.05 `Program.cs`: ProblemDetails + exception handler, Swagger, health check `/health`, request logging, options classes with `ValidateOnStart` (1 h)
- [x] T1.06 `Common/`: `PagedResult<T>`, `ICurrentUser` (returns `demo-shopper`), clock via .NET's built-in `TimeProvider` instead of a custom `IClock` (0.5 h)
- [x] T1.07 Domain: `Category`, `Product` (constructor enforces invariants: price > 0, stock ≥ 0, SKU upper-case) (0.5 h)
- [x] T1.08 Commit: `chore: solution skeleton` / `feat(catalog): domain model` (0.5 h)

**End of day check:** `dotnet run` shows an empty Swagger page and `/health` returns Healthy.

### Tue 22 Dec: REST design + EF Core and PostgreSQL

**Learn (2 h)**
- [x] T1.09 REST: resource naming, status codes (TRD §5.1), ProblemDetails, paging/filtering, OpenAPI. Skim the Microsoft REST API guidelines (collections, filtering, errors sections only).
- [x] T1.10 EF Core: DbContext, `IEntityTypeConfiguration<T>`, migrations, relationships, `AsNoTracking`, projections with `Select`, pagination, indexes. Skip: EF6, lazy-loading proxies, raw ADO.NET.

**Build (4 h)**
- [x] T1.11 `docker-compose.yml` with `postgres:16` (host port 5433 to avoid a local Windows Postgres, named volume); dev password in user-secrets, not in the file (0.5 h)
- [x] T1.12 `CatalogDbContext` (schema `catalog`), entity configurations, snake_case naming, check constraints, `xmin` concurrency token, soft-delete query filter (1 h)
- [x] T1.13 First migration `InitialCatalog`; apply with `dotnet ef database update`; inspect tables in psql/pgAdmin (0.5 h)
- [x] T1.14 `SeedData`: 5 categories, 50 products incl. some stock 0 and ≤ 5 (0.5 h)
- [x] T1.15 `GET /api/products/{id}` and `GET /api/categories` (with product counts) via `MapGroup` (1 h) (US-03, US-06)
- [x] T1.16 Commit + push

**End of day check:** product by id returns 200 / 404 ProblemDetails in Swagger.

### Wed 23 Dec: Catalog search, paging, create/update + Orders data

**Learn (1 h)**
- [x] T1.17 EF Core query performance: `ToQueryString()`, `EXPLAIN ANALYZE`, `pg_trgm` index for `ILIKE '%x%'`; compare plans before/after the index.

**Build (5 h)**
- [x] T1.18 `GET /api/products` with `search`, `categoryId`, `minPrice`, `maxPrice`, `sort`, `page`, `pageSize`; projection to `ProductSummaryDto`; `pg_trgm` index migration (1.5 h) (US-01, US-02)
- [x] T1.19 `POST /api/products` with FluentValidation endpoint filter; duplicate SKU → 409; 201 + Location (1 h) (US-04)
- [ ] T1.20 ~~`PUT` and `DELETE` (soft) `/api/products/{id}`; concurrency conflict → 409~~ **Moved to Week 3** (S priority; protects the Thursday 12 PM PR) (US-05)
- [x] T1.21 Orders module data: `Order`, `OrderItem`, `OrderStatus`; `Order.Cancel()` / `ChangeStatus()` rules; `OrdersDbContext` (schema `orders`), migration (1 h)
- [x] T1.22 `StockService.Reserve/Release` with the atomic conditional `UPDATE` (TRD §6.1) + `ICatalogClient` / `InProcessCatalogClient` (0.5 h)

**End of day check:** search "mouse" + category filter + page 2 works in Swagger; invalid create returns all field errors at once.

### Thu 24 Dec (AM): FastEndpoints Orders + unit tests → PR 12 PM

**Learn (0.5 h)**
- [x] T1.23 FastEndpoints basics: `Endpoint<TRequest, TResponse>`, `Configure()`, validators, `Send.*` helpers. Note differences from minimal APIs as you go (for ADR-003).

**Build (3 h)**
- [x] T1.24 FastEndpoints: `POST /api/orders` (US-08), `GET /api/orders` (US-09), `GET /api/orders/{id}` (US-09), `POST /api/orders/{id}/cancel` (US-10, S) (1.5 h)
- [x] T1.25 Unit tests (MSTest + NSubstitute), at least: (1 h)
  - `Order_Cancel_WhenPending_SetsCancelled`
  - `Order_Cancel_WhenShipped_Throws` (or returns error)
  - `PlaceOrder_WhenStockInsufficient_ReturnsConflict` (substituted `ICatalogClient`)
  - `PlaceOrder_UsesCatalogPrices_NotClientPrices`
  - `CreateProductValidator_RejectsNegativePrice`
- [x] T1.26 README: prerequisites, run steps (compose → migrate → run → Swagger URL), test command; Swagger screenshot (0.5 h)

**PR (by 12 PM)**
- [x] T1.27 Open PR "Week 1: Catalog + Orders API" using the template; note AI-assisted parts; request Vasantha's review
- [ ] T1.28 Trainee Tracker: status, PR link
- [ ] T1.29 Review Vasantha's Week 1 PR (3+ comments)
- [x] T1.30 *(Demo held Mon 28 Dec; feedback and answers in [review-week-1.md](review-week-1.md).)* Demo prep: `docs/demo-week-1.md` (10 min): clean clone → compose up → run → Swagger: search, create product (validation error then success), place order, out-of-stock 409, cancel → tests green

**Week 1 stretch (only if ahead):** `docs/fastendpoints-vs-minimal-apis.md` comparison table.

---

## Week 2: React front end, end to end

**Demo must show:** one complete user flow (browse → cart → order → My orders), PR peer-reviewed.
**Branch:** `feature/week2-react-ui` → PR by **Thu 31 Dec 12 PM**.

### Mon 28 Dec: React 18 + TypeScript

**Learn (2.5 h)**
- [ ] T2.01 React docs "Learn": components, props, state, `useEffect` (and when *not* to use it), lists and keys, controlled forms
- [ ] T2.02 React + TypeScript: typing props, events, `useState<T>`, discriminated unions for loading/error/data. Skip: class components, CRA, Next.js.

**Build (3.5 h)**
- [x] T2.03 `npm create vite@latest shop-web -- --template react-ts` in `frontend/`; ESLint + Prettier; strict TS (0.5 h)
- [x] T2.04 Layout: header (logo, search box, cart badge), main area (1 h)
- [x] T2.05 Product list page with a temporary `fetch` to `/api/products` (replaced Wednesday); `ProductCard` with price formatting (`Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })`) and stock status (1.5 h) (US-01)
- [x] T2.06 Vite dev proxy `/api` → `http://localhost:5080` (0.5 h)

### Tue 29 Dec: Vite + React Router

**Learn (1.5 h)**
- [ ] T2.07 Vite: env vars (`import.meta.env`), proxy, build output. React Router: routes, nested layouts, `useParams`, `useSearchParams`, `useNavigate`. Skip: SSR / framework mode.

**Build (4.5 h)**
- [x] T2.08 Routes: `/` (products), `/products/:id`, `/cart`, `/checkout`, `/orders`, `/orders/:id`, `/admin/products/new`, `/admin/products/:id/edit`, `*` (not found) (1 h)
- [x] T2.09 Filters in the URL (`?search=&categoryId=&sort=&page=`) so a filtered page can be shared/refreshed; pager component (1.5 h) (US-02)
- [x] T2.10 Product detail page with 404 state (1 h) (US-03)
- [x] T2.11 Loading, empty and error components used on every page (1 h)

### Wed 30 Dec: Redux Toolkit + RTK Query + generated client

**Learn (1.5 h)**
- [ ] T2.12 RTK quick start: `configureStore`, `createSlice`, typed hooks. RTK Query: `createApi`, queries vs mutations, `providesTags` / `invalidatesTags`. Read the TanStack Query overview to know the equivalent. Skip: legacy Redux, sagas.

**Build (4.5 h)**
- [x] T2.13 `@rtk-query/codegen-openapi` config; `npm run codegen` from the API's swagger.json; replace Monday's `fetch` with generated hooks (1 h)
- [x] T2.14 Cart slice: add, change quantity, remove, clear; persisted to localStorage; cart page with totals (1 h) (US-07)
- [x] T2.15 Checkout → `POST /api/orders`; show 409 shortages clearly; confirmation page with order number; clear cart (1 h) (US-08)
- [x] T2.16 My orders list + order detail + cancel button (0.5 h) (US-09, US-10)
- [x] T2.17 Admin create/edit product form with server validation errors shown per field (1 h) (US-04). **Create only:** edit moves to Week 3 with its API (T1.20, US-05)

**End of day check:** full flow works by hand; creating a product makes it appear in the list without a refresh (tag invalidation).

### Thu 31 Dec (AM): front-end tests → PR 12 PM

**Learn (0.5 h)**
- [ ] T2.18 Vitest + RTL: query by role/label, `userEvent`, `findBy*` for async; MSW request handlers. Skip: snapshot-only tests, Enzyme, Cypress.

**Build (2.5 h)**
- [ ] T2.19 Test setup: `renderWithProviders` (store + router), MSW server in `setupTests.ts` (0.5 h)
- [ ] T2.20 Tests (4+): (1.5 h)
  - product list renders items from the API
  - typing in search calls the API with `search=` (debounced)
  - "Add to cart" updates the cart badge
  - checkout shows the "insufficient stock" message on a 409
  - (bonus) out-of-stock product has a disabled Add button
- [ ] T2.21 README: frontend run steps, `npm test`, screenshots (0.5 h)

**PR (by 12 PM)**
- [ ] T2.22 PR "Week 2: React UI end to end"; Tracker updated; review Vasantha's PR
- [ ] T2.23 `docs/demo-week-2.md`: browse → search/filter → detail → add 2 items → checkout → My orders → cancel; admin creates a product and it appears; run `npm test`

---

## Week 3: Microservices, auth, caching, micro-frontends

**Demo must show:** secured advanced feature working, integration tests passing.
**Branch:** `feature/week3-services` → PR by **Thu 7 Jan 6 PM**; Friday morning polish; demo Fri 8 Jan.

### Mon 4 Jan: split into services + YARP gateway

**Learn (1.5 h)**
- [ ] T3.01 Service boundaries and database-per-service; YARP routes/clusters config; skim the eShop reference app's structure. Skip: service mesh, Kubernetes.

**Build (4.5 h)**
- [ ] T3.02 Create `ShopLite.Catalog.Api` and `ShopLite.Orders.Api`; move module folders; each has its own DbContext + migrations against `catalogdb` / `ordersdb` (1.5 h)
- [ ] T3.03 Catalog: expose `POST /api/stock/reservations` and `/api/stock/releases` (0.5 h)
- [ ] T3.04 Orders: `HttpCatalogClient : ICatalogClient` with typed `HttpClient`; swap DI registration; compensation on save failure (1 h)
- [ ] T3.05 `ShopLite.Gateway` with YARP: `/api/products/**`, `/api/categories/**` → catalog; `/api/orders/**`, `/api/admin/**` → orders; **no** route for `/api/stock/**` (1 h)
- [ ] T3.06 Point the UI proxy at the gateway; full flow still works (0.5 h)

### Tue 5 Jan: .NET Aspire

**Learn (1.5 h)**
- [ ] T3.07 What is Aspire: AppHost, resources, references, service discovery, ServiceDefaults, dashboard. Check which Aspire version supports `net10.0` service projects (TRD §12). Skip: Aspire cloud deployment.

**Build (4.5 h)**
- [ ] T3.08 `ShopLite.AppHost`: Postgres with `catalogdb` + `ordersdb`, Redis, catalog, orders (references catalog), gateway, frontend (npm app) (2 h)
- [ ] T3.09 `ShopLite.ServiceDefaults`: health checks, service discovery, OpenTelemetry defaults; call from each service (1 h)
- [ ] T3.10 Replace hard-coded URLs/connection strings with Aspire references (`https+http://catalog`) (1 h)
- [ ] T3.11 README: one-command run `dotnet run --project src/ShopLite.AppHost`; dashboard screenshot (0.5 h) (US-14)

### Wed 6 Jan: JWT auth + Redis caching

**Learn (1.5 h)**
- [ ] T3.12 JWT bearer in ASP.NET Core: claims, roles, policies, `[Authorize]` / `RequireAuthorization`. Cache-aside with `IDistributedCache`. Skip: IdentityServer, OAuth flows deep dive.

**Build (4.5 h)**
- [ ] T3.13 Gateway: dev-only `POST /api/auth/token` with seeded users from user-secrets (1 h) (US-12)
- [ ] T3.14 Services: JWT validation, policies `AdminOnly` / `Shopper`; `ICurrentUser` reads `sub`; own-orders-only → 404 for others (1 h)
- [ ] T3.15 Admin order endpoints: list all, change status (US-11) (1 h)
- [ ] T3.16 Redis cache-aside for product list + detail with versioned keys; invalidate on create/update/delete (ADR-006) (1 h) (US-13)
- [ ] T3.17 UI: sign-in page, token in RTK Query `prepareHeaders`, hide admin routes for shoppers, redirect on 401 (0.5 h)

### Thu 7 Jan: Module Federation + integration tests → PR 6 PM

**Learn (1 h)**
- [ ] T3.18 Module Federation concepts: host/remote, exposes, shared singletons, runtime loading. **Time-box a spike to 1 h**; if blocked, use the TRD §12 fallback. Skip: webpack internals, multi-framework MFEs.

**Build (4 h)**
- [ ] T3.19 Split UI: `frontend/shell` (from shop-web) + `frontend/catalog-remote` exposing `ProductList`, `ProductDetail`; shared react/react-dom/router/redux; `onAddToCart` callback; error boundary fallback (2 h)
- [ ] T3.20 `tests/ShopLite.IntegrationTests` with `WebApplicationFactory` + Testcontainers Postgres, 5+ tests: (2 h)
  - create product → appears in search
  - place order reduces stock
  - two concurrent orders for the last item → one 201, one 409
  - orders without token → 401; shopper on admin endpoint → 403
  - shopper cannot read another shopper's order → 404
- [ ] T3.21 PR "Week 3: services, auth, cache, micro-frontends"; Tracker; review Vasantha's PR

### Fri 8 Jan (AM): polish, then demo
- [ ] T3.22 Fresh clone test of the README steps; fix anything missing
- [ ] T3.23 `docs/demo-week-3.md`: Aspire dashboard → sign in as shopper → place order → show trace hop → second product list call hits cache → sign in as admin → change status → run integration tests

---

## Week 4: Production readiness + final demo

**Demo must show:** architecture walk-through, CI green, README + design notes.
**Branch:** `feature/week4-prod-ready` → final PR by **Thu 14 Jan 6 PM**; demo Fri 15 Jan.

### Mon 11 Jan: Docker

**Learn (1.5 h)**
- [ ] T4.01 Multi-stage Dockerfiles for .NET (sdk → aspnet runtime, non-root user, layer caching of `restore`); Docker Compose services, env, depends_on with health checks. Skip: Kubernetes, Helm.

**Build (4.5 h)**
- [ ] T4.02 Dockerfiles for catalog, orders, gateway (1.5 h)
- [ ] T4.03 Dockerfiles for shell + catalog-remote (build with Node, serve with nginx) (1 h)
- [ ] T4.04 `docker-compose.yml`: postgres, redis, catalog, orders, gateway, shell, catalog-remote; `.env.example`; migrations applied at startup in compose (dev only) (2 h) (US-14)

### Tue 12 Jan: GitHub Actions CI

**Learn (1 h)**
- [ ] T4.05 GitHub Actions for .NET and Node: workflows, jobs, caching (`actions/setup-dotnet`, `actions/setup-node` cache), test reports.

**Build (5 h)**
- [ ] T4.06 `.github/workflows/ci.yml` on `pull_request` and `push` to main: (2.5 h)
  - backend: restore → build → unit tests → integration tests (Testcontainers on `ubuntu-latest`)
  - frontend: `npm ci` → lint → test → build (both apps)
  - docker: `docker compose build`
- [ ] T4.07 CI badge in README; make the CI check required on `main` (0.5 h) (US-15)
- [ ] T4.08 Buffer: fix whatever breaks in CI (it always does) (2 h)

### Wed 13 Jan: observability + resilience

**Learn (1.5 h)**
- [ ] T4.09 .NET observability with OpenTelemetry: traces, metrics, logs, `ActivitySource`, `Meter`; health checks; `Microsoft.Extensions.Http.Resilience` (retry, timeout, circuit breaker). Skip: Prometheus/Grafana setup.

**Build (4.5 h)**
- [ ] T4.10 Custom span `PlaceOrder` + counter `shoplite.orders.placed` + histogram `shoplite.orders.value` (1 h)
- [ ] T4.11 Health checks: DB + Redis in `/health`, `/alive`; compose health checks use them (1 h)
- [ ] T4.12 `AddStandardResilienceHandler` on the catalog client; idempotency via `orderReference`; Catalog down → Orders returns 503 quickly (1.5 h) (US-16)
- [ ] T4.13 Verify: one "place order" trace across gateway → orders → catalog → DB in the Aspire dashboard; screenshot (1 h)

### Thu 14 Jan: stretch + docs → final PR 6 PM

**Build (6 h)**
- [ ] T4.14 (stretch, max 2 h) Pub/Sub emulator in AppHost/compose; publish `OrderPlaced` after save; a subscriber logs it (US-17)
- [ ] T4.15 `docs/architecture.md`: final diagram, component responsibilities, flows, update ADRs in TRD §10 with what actually happened (1.5 h)
- [ ] T4.16 README final: overview, architecture image, prerequisites, run with Aspire / compose, tests, CI badge, screenshots (1 h)
- [ ] T4.17 `docs/demo-week-4.md`: 10-minute final demo script (0.5 h)
- [ ] T4.18 Final PR; Tracker; review Vasantha's final PR (1 h)

### Fri 15 Jan (AM): rehearse, then final demo
- [ ] T4.19 Clean-clone dry run of `docker compose up` and the demo script, timed to 10 minutes
- [ ] T4.20 Prepare answers to likely "why" questions from TRD §10 (modular monolith first, no repository, stock reservation gap, cache invalidation, why JWT validated in each service)

---

## Scope control

If a day runs over, drop in this order (lowest value first): T4.14 Pub/Sub → T1.20 edit/delete
(move to Week 3) → T3.15 admin status → extra tests beyond the minimums. **Never drop:** README run
steps, the weekly PR, the demo script, the peer review.
