# ShopLite: Technical Requirements Document (TRD)

| | |
|---|---|
| Product | ShopLite: Product Catalog & Orders |
| Author | Pankaj Gupta |
| Status | Draft v1 (20 Dec 2026), updated as each week lands |
| Related | [PRD.md](PRD.md) (what and why), [TASKS.md](TASKS.md) (when) |

This document says **how** ShopLite is built and **why** each choice was made. Section 10 holds
the decision records; read those before a demo, because "why" questions are a quarter of the score.

---

## 1. Tech stack

| Layer | Choice | Week |
|---|---|---|
| Runtime | .NET 10 (`net10.0`), C# latest, nullable on, warnings as errors | 1 |
| Catalog API style | ASP.NET Core **minimal APIs** with route groups | 1 |
| Orders API style | **FastEndpoints** (REPR pattern: Request, Endpoint, Response) | 1 |
| Validation | FluentValidation (built into FastEndpoints; endpoint filter for minimal APIs) | 1 |
| Data | EF Core 10 + Npgsql, PostgreSQL 16 | 1 |
| API docs | OpenAPI via **FastEndpoints.Swagger (NSwag)**: documents both minimal APIs and FastEndpoints (Swashbuckle can't see FastEndpoints), Swagger UI | 1 |
| Unit tests | MSTest + NSubstitute (+ FluentAssertions or Shouldly optional) | 1 |
| Front end | React 18 + TypeScript, Vite, React Router | 2 |
| State / data | Redux Toolkit (cart slice) + RTK Query (server data) with `@rtk-query/codegen-openapi` | 2 |
| UI tests | Vitest + React Testing Library + MSW | 2 |
| Gateway | YARP reverse proxy | 3 |
| Orchestration | .NET Aspire AppHost + ServiceDefaults | 3 |
| Auth | JWT bearer (HS256, dev token endpoint), role policies | 3 |
| Cache | Redis via `IDistributedCache` (StackExchange.Redis) | 3 |
| Micro-frontends | Module Federation for Vite (`@module-federation/vite`) | 3 |
| Integration tests | `WebApplicationFactory` + Testcontainers for PostgreSQL | 3 |
| Observability | OpenTelemetry (traces, metrics, logs) via ServiceDefaults, Aspire dashboard | 4 |
| Resilience | `Microsoft.Extensions.Http.Resilience` standard handler | 4 |
| Containers / CI | Multi-stage Dockerfiles, Docker Compose, GitHub Actions | 4 |
| Messaging (stretch) | Google Cloud Pub/Sub emulator | 4 |

Package versions are pinned centrally in `Directory.Packages.props` (Central Package Management).

---

## 2. Architecture

The system **evolves** over the 4 weeks. This is deliberate (see ADR-001): start simple, then split
once the boundaries are proven.

### 2.1 Weeks 1–2: modular monolith

One API process, two **modules** (Catalog, Orders) that do not touch each other's tables. Orders
talks to Catalog only through an interface, `ICatalogClient`.

```mermaid
flowchart LR
  UI[React app<br/>Vite :5173] -->|/api via dev proxy| API
  subgraph API[ShopLite.Api :5080]
    C[Catalog module<br/>minimal APIs]
    O[Orders module<br/>FastEndpoints]
    O -->|ICatalogClient<br/>in-process| C
  end
  C --> DB[(PostgreSQL<br/>schema: catalog)]
  O --> DB2[(PostgreSQL<br/>schema: orders)]
```

### 2.2 Weeks 3–4: microservices + micro-frontends

The same modules become separate services, each with its own database. `ICatalogClient` gets an
HTTP implementation; nothing else in Orders changes.

```mermaid
flowchart LR
  subgraph Browser
    Shell[Shell app<br/>layout, auth, cart, orders]
    Remote[Catalog remote<br/>product list + detail]
    Shell -. loads at runtime .-> Remote
  end
  Shell --> GW
  Remote --> GW
  GW[YARP Gateway<br/>+ dev token endpoint] --> CAT[Catalog API]
  GW --> ORD[Orders API]
  ORD -->|HTTP + resilience| CAT
  CAT --> CDB[(catalogdb)]
  CAT --> R[(Redis)]
  ORD --> ODB[(ordersdb)]
  ORD -. OrderPlaced (stretch) .-> PS[[Pub/Sub emulator]]
  AH[Aspire AppHost] -. starts + wires .-> GW & CAT & ORD & CDB & ODB & R
```

### 2.3 Responsibilities

| Component | Owns | Does not |
|---|---|---|
| Catalog | Products, categories, stock quantity, reserve/release stock | Know about orders or customers |
| Orders | Orders, order lines, status workflow, customer's order history | Store current product data (only snapshots) |
| Gateway | Single entry URL, routing, CORS, dev token issuing | Business logic |
| Shell (UI) | Layout, routing, sign-in, cart, checkout, orders pages | Product list/detail rendering |
| Catalog remote (UI) | Product list, search, product detail | Cart state (it dispatches "add to cart" through a shared store/callback) |

---

## 3. Repository layout

```
/
├─ src/
│  ├─ ShopLite.Api/                  # Weeks 1–2: single host
│  │  ├─ Program.cs
│  │  ├─ Catalog/
│  │  │  ├─ Domain/        Product.cs, Category.cs
│  │  │  ├─ Data/          CatalogDbContext.cs, Configurations/, Migrations/, SeedData.cs
│  │  │  ├─ Contracts/     ProductDto.cs, CreateProductRequest.cs, ...
│  │  │  ├─ Validation/    CreateProductValidator.cs, ...
│  │  │  ├─ Services/      ProductService.cs, StockService.cs
│  │  │  └─ Endpoints/     ProductEndpoints.cs, CategoryEndpoints.cs   (MapGroup)
│  │  ├─ Orders/
│  │  │  ├─ Domain/        Order.cs, OrderItem.cs, OrderStatus.cs
│  │  │  ├─ Data/          OrdersDbContext.cs, Configurations/, Migrations/
│  │  │  ├─ Services/      OrderService.cs, ICatalogClient.cs, InProcessCatalogClient.cs
│  │  │  └─ Endpoints/     PlaceOrder/ (Endpoint, Request, Validator), GetOrder/, ListMyOrders/, CancelOrder/
│  │  └─ Common/           ProblemDetails setup, PagedResult<T>, CurrentUser, Clock
│  │
│  ├─ ShopLite.Catalog.Api/          # Week 3: Catalog module moved here
│  ├─ ShopLite.Orders.Api/           # Week 3: Orders module moved here (HttpCatalogClient)
│  ├─ ShopLite.Gateway/              # Week 3: YARP + /api/auth/token
│  ├─ ShopLite.AppHost/              # Week 3: Aspire orchestration
│  └─ ShopLite.ServiceDefaults/      # Week 3: OTel, health, service discovery, resilience
├─ tests/
│  ├─ ShopLite.UnitTests/            # MSTest + NSubstitute
│  └─ ShopLite.IntegrationTests/     # Week 3: WebApplicationFactory + Testcontainers
├─ frontend/
│  ├─ shop-web/                      # Week 2: single Vite app
│  ├─ shell/                         # Week 3: host app (evolved from shop-web)
│  └─ catalog-remote/                # Week 3: federated catalog UI
├─ docs/                             # PRD, TRD, TASKS, demo scripts, architecture diagram
├─ docker-compose.yml                # Week 1: postgres only → Week 4: whole system
└─ .github/workflows/ci.yml          # Week 4
```

### 3.1 Layering inside a module

```
Endpoint  →  Service  →  DbContext (EF Core)  →  PostgreSQL
   │            │
 Request/     Domain entity
 Response     (business rules live here, e.g. Order.Cancel())
 DTOs
```

- **Endpoints** are thin: bind the request, call one service method, map the result to an HTTP status.
- **Services** hold use-case logic (place order, search products) and own the transaction.
- **Domain entities** guard their own invariants (an `Order` refuses an invalid status change).
- **No repository layer over EF Core** (ADR-002). Services use the DbContext directly.
- **DTOs never expose entities**: read queries project straight into DTOs with `Select`.

---

## 4. Data model

PostgreSQL, snake_case names (via `EFCore.NamingConventions`). Weeks 1–2: one database, two schemas
(`catalog`, `orders`). Week 3: two databases (`catalogdb`, `ordersdb`) with the same tables.

```mermaid
erDiagram
  CATEGORY ||--o{ PRODUCT : contains
  ORDER ||--|{ ORDER_ITEM : has
  PRODUCT ||..o{ ORDER_ITEM : "referenced by id only (no FK across modules)"

  CATEGORY {
    uuid id PK
    varchar name UK
    timestamptz created_at
  }
  PRODUCT {
    uuid id PK
    varchar sku UK
    varchar name
    text description
    numeric price
    int stock_quantity
    uuid category_id FK
    varchar image_url
    bool is_active
    timestamptz created_at
    timestamptz updated_at
    xid xmin "concurrency token"
  }
  ORDER {
    uuid id PK
    varchar order_number UK
    varchar customer_id
    varchar status
    numeric total_amount
    timestamptz created_at
    timestamptz updated_at
  }
  ORDER_ITEM {
    uuid id PK
    uuid order_id FK
    uuid product_id
    varchar product_name "snapshot"
    varchar sku "snapshot"
    numeric unit_price "snapshot"
    int quantity
    numeric line_total
  }
```

### 4.1 Column rules

| Table.column | Type | Rule |
|---|---|---|
| `product.sku` | `varchar(32)` | Unique, stored upper-case |
| `product.name` | `varchar(100)` | Required |
| `product.price` | `numeric(10,2)` | `> 0` (check constraint). C# type `decimal`, never `double` |
| `product.stock_quantity` | `int` | `>= 0` (check constraint: the DB is the last line of defence against overselling) |
| `product.is_active` | `bool` | Soft delete flag; global query filter hides inactive products from shopper queries |
| `product.xmin` | system column | Mapped as row version → optimistic concurrency (US-05) |
| `order.order_number` | `varchar(20)` | `SL-yyyyMMdd-NNNN`, unique |
| `order.customer_id` | `varchar(64)` | Weeks 1–2: `"demo-shopper"`; Week 3+: JWT `sub` claim |
| `order.status` | `varchar(20)` | Enum stored as string (readable in the DB) |
| `order_item.product_id` | `uuid` | **No foreign key**: products live in another module/database |

### 4.2 Indexes

| Index | Why |
|---|---|
| `ux_product_sku` unique | SKU lookups and uniqueness |
| `ix_product_category_id` | Category filter |
| `ix_product_name_trgm` GIN (`pg_trgm`) | Fast `ILIKE '%term%'` search (learning: read the plan with `EXPLAIN ANALYZE` before/after) |
| `ix_products_sku_trgm` GIN (`pg_trgm`) | Same for SKU. Search is `name OR sku`, so PostgreSQL needs an index on both sides |
| `ix_product_active_name` on (`is_active`, `name`) | Default sorted list |
| `ux_category_name` unique on `lower(name)` | Case-insensitive unique category |
| `ix_order_customer_created` on (`customer_id`, `created_at desc`) | "My orders" newest first |
| `ux_order_number` unique | Look-ups by order number |

### 4.3 Seed data

`SeedData` runs at startup in Development only, if the tables are empty: 5 categories
(Electronics, Books, Home & Kitchen, Sports, Stationery) and 50 products with a few at stock 0 and
a few at stock ≤ 5 so every stock status shows in the demo. `CatalogBulkSeeder` then tops up generated
products to `Catalog:GeneratedProductCount` (2,000 in Development) for realistic paging and latency.

---

## 5. API design

Base path `/api`. JSON, camelCase. Ids are GUIDs. Times are UTC ISO-8601.

### 5.1 Conventions

| Situation | Status | Body |
|---|---|---|
| Read OK | 200 | DTO / `PagedResult<T>` |
| Created | 201 + `Location` | Created DTO |
| Action with no body | 204 | — |
| Validation failed | 400 | ProblemDetails with `errors: { field: [messages] }` |
| Not signed in / bad token | 401 | ProblemDetails |
| Signed in but wrong role | 403 | ProblemDetails |
| Not found (or not yours) | 404 | ProblemDetails |
| Business rule conflict (stock, status, duplicate SKU, concurrency) | 409 | ProblemDetails with a `code` extension, e.g. `insufficient_stock` |
| Dependency down after retries | 503 | ProblemDetails |
| Unhandled error | 500 | ProblemDetails with `traceId`, no stack trace |

Every ProblemDetails includes a `traceId` extension, so an error in the UI can be found in the logs.

Paged responses:
```json
{ "items": [ ... ], "page": 1, "pageSize": 20, "totalCount": 137, "totalPages": 7 }
```

### 5.2 Catalog API (minimal APIs)

| Method | Route | Auth (Week 3+) | Story | Responses |
|---|---|---|---|---|
| GET | `/api/products?search&categoryId&minPrice&maxPrice&sort&page&pageSize` | Anonymous | US-01, 02 | 200, 400 |
| GET | `/api/products/{id}` | Anonymous | US-03 | 200, 404 |
| POST | `/api/products` | Admin | US-04 | 201, 400, 409 |
| PUT | `/api/products/{id}` | Admin | US-05 | 200, 400, 404, 409 |
| DELETE | `/api/products/{id}` | Admin | US-05 | 204, 404 |
| GET | `/api/categories` | Anonymous | US-06 | 200 |
| POST | `/api/categories` | Admin | US-06 | 201, 400, 409 |
| POST | `/api/stock/reservations` | Service-to-service | US-08 | 200, 400, 404, 409 |
| POST | `/api/stock/releases` | Service-to-service | US-10 | 204 |

Example: create product
```http
POST /api/products
{ "sku": "kb-mech-001", "name": "Mechanical Keyboard", "description": "Blue switches",
  "price": 3499.00, "stockQuantity": 25, "categoryId": "6f1c...", "imageUrl": null }

201 Created
Location: /api/products/0b7e...
{ "id": "0b7e...", "sku": "KB-MECH-001", "name": "Mechanical Keyboard", "price": 3499.00,
  "stockQuantity": 25, "stockStatus": "InStock", "category": { "id": "6f1c...", "name": "Electronics" }, ... }
```

Example: stock reservation (called by Orders)
```http
POST /api/stock/reservations
{ "orderReference": "SL-20261224-0007",
  "items": [ { "productId": "0b7e...", "quantity": 2 }, { "productId": "91aa...", "quantity": 1 } ] }

200 OK
{ "items": [ { "productId": "0b7e...", "sku": "KB-MECH-001", "name": "Mechanical Keyboard", "unitPrice": 3499.00, "quantity": 2 }, ... ] }

409 Conflict
{ "title": "Insufficient stock", "status": 409, "code": "insufficient_stock",
  "shortages": [ { "productId": "91aa...", "requested": 1, "available": 0 } ], "traceId": "..." }
```

### 5.3 Orders API (FastEndpoints)

| Method | Route | Auth (Week 3+) | Story | Responses |
|---|---|---|---|---|
| POST | `/api/orders` | Shopper | US-08 | 201, 400, 404, 409 |
| GET | `/api/orders?page&pageSize` | Shopper (own) | US-09 | 200 |
| GET | `/api/orders/{id}` | Shopper (own) / Admin | US-09 | 200, 404 |
| POST | `/api/orders/{id}/cancel` | Shopper (own) | US-10 | 200, 404, 409 |
| GET | `/api/admin/orders?status&page&pageSize` | Admin | US-11 | 200 |
| PATCH | `/api/admin/orders/{id}/status` | Admin | US-11 | 200, 400, 404, 409 |

Example: place order
```http
POST /api/orders
{ "items": [ { "productId": "0b7e...", "quantity": 2 } ] }

201 Created
Location: /api/orders/5d2a...
{ "id": "5d2a...", "orderNumber": "SL-20261224-0007", "status": "Pending",
  "items": [ { "productId": "0b7e...", "productName": "Mechanical Keyboard", "unitPrice": 3499.00, "quantity": 2, "lineTotal": 6998.00 } ],
  "totalAmount": 6998.00, "createdAt": "2026-12-24T06:10:00Z" }
```

### 5.4 Auth (Gateway, Week 3)

| Method | Route | Body | Response |
|---|---|---|---|
| POST | `/api/auth/token` | `{ "username": "shopper1", "password": "..." }` | `{ "accessToken": "...", "expiresIn": 3600, "roles": ["Shopper"] }` |

Dev-only (registered only when `Environment == Development`); users and passwords come from
user-secrets, never from the repo.

---

## 6. Key flows

### 6.1 Place order

```mermaid
sequenceDiagram
  autonumber
  participant UI as Shell UI
  participant GW as Gateway
  participant O as Orders API
  participant C as Catalog API
  participant CDB as catalogdb
  participant ODB as ordersdb

  UI->>GW: POST /api/orders {items} + JWT
  GW->>O: forward
  O->>O: validate request, merge duplicate lines
  O->>C: POST /api/stock/reservations
  C->>CDB: BEGIN; UPDATE product SET stock = stock - qty WHERE id=? AND stock >= qty (per line)
  alt every line updated
    C->>CDB: COMMIT
    C-->>O: 200 prices + names
    O->>ODB: INSERT order + items (snapshots), status Pending
    alt save OK
      O-->>UI: 201 order
    else save fails
      O->>C: POST /api/stock/releases (compensation)
      O-->>UI: 500 ProblemDetails
    end
  else a line is short
    C->>CDB: ROLLBACK
    C-->>O: 409 shortages
    O-->>UI: 409 insufficient_stock
  end
```

**Why the conditional `UPDATE ... WHERE stock >= qty`:** it checks and decrements in one atomic
statement, so two simultaneous orders cannot both take the last item. If it affects 0 rows, that
line is short. All lines run in one transaction, so it is all-or-nothing. (Weeks 1–2: same logic,
called in-process through `InProcessCatalogClient`.)

**Known gap (documented on purpose):** if Orders crashes between reservation and save, stock stays
reserved. The real fix is the outbox pattern or a saga; that is out of scope for 4 weeks and is
discussed in ADR-004 so it can be explained in the demo.

### 6.2 Order status workflow

```mermaid
stateDiagram-v2
  [*] --> Pending : placed
  Pending --> Confirmed : admin
  Confirmed --> Shipped : admin
  Shipped --> Delivered : admin
  Pending --> Cancelled : shopper or admin (stock released)
  Confirmed --> Cancelled : admin (stock released)
  Delivered --> [*]
  Cancelled --> [*]
```

The transitions live in `Order.ChangeStatus()` / `Order.Cancel()`; they are pure C# and therefore
easy to unit test (TASKS Week 1).

### 6.3 Cached product read (Week 3)

```mermaid
sequenceDiagram
  participant C as Catalog API
  participant R as Redis
  participant DB as catalogdb
  C->>R: GET products:v{N}:{hash(query)}
  alt hit
    R-->>C: cached JSON
  else miss
    C->>DB: query
    DB-->>C: rows
    C->>R: SET key, TTL 5 min
  end
```

**Invalidation (ADR-006):** `IDistributedCache` cannot delete by prefix, so list keys include a
version number `N` stored at `products:version`. Any create/update/delete increments the version
(old list keys simply expire) and removes `product:{id}`. Detail TTL 10 min.

---

## 7. Cross-cutting concerns

### 7.1 Validation and errors
- FluentValidation validators per request (FastEndpoints wires them automatically; minimal APIs use a small generic endpoint filter).
- `builder.Services.AddProblemDetails()` + `app.UseExceptionHandler()` + `IExceptionHandler` that maps known exceptions (e.g. `DbUpdateConcurrencyException` → 409).
- Domain/service methods return results (`Result<T>` or typed errors) for expected failures; exceptions only for the unexpected.

### 7.2 Configuration and secrets
- Options pattern with `ValidateOnStart()`: `JwtOptions`, `CacheOptions`, `CatalogClientOptions`.
- Connection strings: Weeks 1–2 from `appsettings.Development.json` pointing at Docker Postgres with a throwaway dev password via user-secrets; Week 3+ injected by Aspire; Week 4 compose via `.env` (only `.env.example` is committed).
- `dotnet user-secrets` for JWT signing key and seeded user passwords.

### 7.3 Current user
`ICurrentUser` abstraction: Weeks 1–2 returns `"demo-shopper"`; Week 3 reads `sub` and roles from
`HttpContext.User`. Services depend on the interface, so the switch is one DI line.

### 7.4 Security (Week 3)
- JWT bearer: HS256, issuer `shoplite-dev`, audience `shoplite-api`, 60-minute lifetime, 1-minute clock skew.
- Policies: `AdminOnly` (role Admin), `Shopper` (role Shopper or Admin).
- Each service validates the token itself (defence in depth); the gateway just forwards `Authorization`.
- Stock endpoints are internal: in Week 3 the gateway does **not** route `/api/stock/**`, so only Orders can reach it.
- CORS allows only the UI origins configured in settings.

### 7.5 Logging and observability (Week 4)
- `ServiceDefaults.AddServiceDefaults()`: OpenTelemetry tracing (ASP.NET Core, HttpClient, EF Core/Npgsql), metrics (runtime, ASP.NET Core), OTLP export to the Aspire dashboard.
- Custom `ActivitySource("ShopLite.Orders")` span `PlaceOrder` with tags `order.number`, `order.line_count`.
- Custom metric counter `shoplite.orders.placed` and histogram `shoplite.orders.value`.
- Health: `/health` (DB and Redis reachable) and `/alive` (process up).

### 7.6 Resilience (Week 4)
`HttpCatalogClient` uses `AddStandardResilienceHandler()` with: total timeout 10 s, attempt timeout 2 s,
3 retries with exponential back-off + jitter (only for idempotent/safe calls and transient errors),
circuit breaker. **Reservations are not blindly retried** after a timeout because the first call may
have succeeded; the `orderReference` in the request makes a retry detectable (idempotency key).

---

## 8. Front end

### 8.1 Week 2: `frontend/shop-web`

```
src/
  app/            store.ts, hooks.ts (typed useAppDispatch/useAppSelector)
  api/            emptyApi.ts, shopApi.generated.ts (RTK Query codegen from OpenAPI), shopApi.ts (our tag rules), errors.ts
  features/
    products/     ProductListPage, ProductDetailPage, ProductCard, ProductFilters, ProductGridSkeleton, ProductForm (admin)
    cart/         cartSlice.ts, cartStorage.ts, CartPage, CartBadge, QuantityStepper, AddToCartButton
    orders/       CheckoutPage, OrderConfirmationPage, MyOrdersPage, OrderDetailPage, OrderStatusBadge
  components/     Layout, Pager, Spinner, ErrorMessage, Money, Icon, ProductImage
  styles/         base.css (design variables, buttons, badges), then one file per area
public/images/products/   demo photos + CREDITS.md
  test/           msw handlers, render helper with store + router
```

- **Server data in RTK Query, client state in a slice.** Products and orders are never copied into Redux slices; only the cart is.
- Cache tags: `Products`, `Orders`, `Categories`. Creating a product invalidates `Products` and `Categories` so lists refresh; placing or cancelling an order invalidates `Orders` and `Products` (stock changed).
- Generated client: `npm run codegen` reads `http://localhost:5080/swagger/v1/swagger.json` and writes typed hooks such as `useGetProductsQuery`. Re-run after API changes.
- Vite dev proxy: `/api` → `http://localhost:5080`, so no CORS in development.
- Cart persisted to `localStorage` with a small store subscriber.
- Styling: plain CSS with variables, no framework or component library. Phone layouts start at 900 px and 560 px.
- Photos: `imageUrl` from the API; the category's icon when it is missing or fails to load.
- Know the TanStack Query equivalent: `useQuery({ queryKey: ['products', filters], queryFn })` ≈ RTK Query endpoint; `invalidateQueries` ≈ tag invalidation.

### 8.2 Week 3: micro-frontends
- `shell` (host, port 5173): layout, router, sign-in, cart, checkout, orders, Redux store.
- `catalog-remote` (port 5174): exposes `./ProductList` and `./ProductDetail`.
- Shared singletons: `react`, `react-dom`, `react-router-dom`, `react-redux`, `@reduxjs/toolkit`.
- The remote receives an `onAddToCart(product)` callback prop from the shell, so it does not depend on the shell's store shape (loose coupling).
- Shell shows a fallback ("Catalog is unavailable") if the remote fails to load (React `Suspense` + error boundary).

---

## 9. Testing strategy

| Level | Tool | What | Target |
|---|---|---|---|
| Unit (backend) | MSTest + NSubstitute | Order status rules, order totals, `OrderService.PlaceOrder` with a substituted `ICatalogClient`, validators | W1: 3+; W4: ~20 |
| Integration (backend) | WebApplicationFactory + Testcontainers PostgreSQL | Real HTTP + real DB: create product → search; place order reduces stock; concurrent orders for last item → one 201, one 409; 401/403 rules | W3: 5+ |
| Component (UI) | Vitest + RTL + MSW | Product list renders from API; search debounce calls API; add to cart updates badge; checkout shows 409 message | W2: 4+ |
| Manual demo | README steps | Clean-clone run, demo script | Every week |

Rules: test **behaviour**, not implementation; one reason to fail per test; names like
`PlaceOrder_WhenStockInsufficient_ReturnsConflict`.

---

## 10. Architecture decision records (ADRs)

Short form: context → decision → consequence. Add one whenever a "why" question could come up.

**ADR-001 Modular monolith first, split in Week 3.**
Context: the plan builds the API in Week 1 and splits services in Week 3. Decision: one host with
strict module boundaries (separate schemas, separate DbContexts, Orders → Catalog only via
`ICatalogClient`). Consequence: Weeks 1–2 are simpler to run and debug; the Week 3 split is mostly
moving folders and swapping one DI registration.

**ADR-002 No repository pattern over EF Core.**
`DbContext` already is a unit of work and `DbSet` a repository. An extra layer adds code without
adding testability, because business rules are tested on domain entities and services use
substituted `ICatalogClient`; data access is covered by integration tests against real Postgres.

**ADR-003 Minimal APIs for Catalog, FastEndpoints for Orders.**
Required by the plan as a comparison. Minimal APIs: zero dependencies, good for simple CRUD.
FastEndpoints: one class per endpoint (REPR), built-in validation and grouping, scales better for
many endpoints. Record the observed trade-offs in `docs/fastendpoints-vs-minimal-apis.md` for the demo.

**ADR-004 Synchronous stock reservation with compensation.**
Orders reserves stock over HTTP before saving the order and releases it if the save fails. Simple
and correct for the happy path; the crash window is a known gap. Production answer: transactional
outbox + saga, or reserve-on-event. Out of scope; explain in demo.

**ADR-005 Dev token endpoint instead of an identity provider.**
The plan skips IdentityServer/OAuth deep dives. A dev-only endpoint issuing standard JWTs exercises
everything the services need (validation, roles, policies) and is replaceable by Entra ID/Auth0
by changing only the authority settings.

**ADR-006 Versioned cache keys for list invalidation.**
`IDistributedCache` has no "delete by prefix". Including a version counter in list keys makes
invalidation one `INCR`; stale entries just expire.

**ADR-007 RTK Query with generated client.**
Generating hooks and types from OpenAPI keeps the UI and API contracts in sync and removes
hand-written fetch code (the plan's "skip").

**ADR-008 Money as `decimal` / `numeric(10,2)`, single currency.**
Floating point cannot represent money exactly. Single currency keeps the scope small.

**ADR-009 .NET 10 instead of .NET 8 (29 Dec 2026).**
Context: the plan names .NET 8, but its support ended on 10 Nov 2026 (Week 1 review). Decision: target
.NET 10 (LTS, supported until 14 Nov 2028); not .NET 11, which has the same end date but is only weeks old.
Consequence: only versions changed, no C# code. `YamlDotNet` is pinned to a version without a known vulnerability.

---

## 11. Local development

| What | Week 1–2 | Week 3 | Week 4 |
|---|---|---|---|
| Start DB | `docker compose up -d postgres` | (Aspire starts it) | `docker compose up` |
| Start API | `dotnet run --project src/ShopLite.Api` | `dotnet run --project src/ShopLite.AppHost` | (compose) |
| Start UI | `cd frontend/shop-web && npm run dev` | (Aspire starts it) | (compose, nginx) |
| Swagger | http://localhost:5080/swagger | via gateway | via gateway |

---

## 12. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Weeks 1 and 2 are short (holidays; PR due Thu 12 PM) | Scope slips | Must-haves only in those weeks; S/C stories move to Week 3 |
| Module Federation with Vite is the least mature piece | Week 3 demo at risk | Time-box a spike Thursday morning; fallback: shell loads remote via plain dynamic `import()` from its served URL |
| Aspire version vs `net10.0` projects | Build issues | Check the Aspire version's support matrix on Week 3 Tuesday morning; AppHost may target a newer TFM than the services |
| Testcontainers needs Docker running in CI | Integration tests fail in CI | GitHub-hosted Ubuntu runners have Docker; run integration tests on `ubuntu-latest` |
| AI-generated code not understood | Low "Understanding" score | Note AI-assisted parts in each PR; re-read and annotate before demo |
