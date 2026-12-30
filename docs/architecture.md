# ShopLite: architecture (as built, end of Week 1)

| | |
|---|---|
| Status | Week 1 complete: Catalog + Orders API on PostgreSQL. PR #1 |
| Shape | **Modular monolith**: one ASP.NET Core process, two modules with hard boundaries |
| Next | Week 2: React UI. Week 3: split into microservices behind a YARP gateway (diagram §8) |
| Related | [PRD](PRD.md) · [TRD](TRD.md) · [Task plan](TASKS.md) · [Demo script](demo-week-1.md) · [Minimal APIs vs FastEndpoints](fastendpoints-vs-minimal-apis.md) |

---

## 1. System overview

```mermaid
flowchart LR
    Client["Browser / Swagger UI / curl"]

    subgraph Host["ShopLite.Api (.NET 10, Kestrel :5080)"]
        direction TB
        MW["Middleware pipeline<br/>exception handler · status code pages"]
        subgraph Catalog["Catalog module (minimal APIs)"]
            CE["/api/products<br/>/api/categories"]
            SS["StockService<br/>atomic reserve / release"]
            CDB["CatalogDbContext"]
        end
        subgraph Orders["Orders module (FastEndpoints)"]
            OE["/api/orders..."]
            OS["OrderService"]
            CC["ICatalogClient<br/>(InProcessCatalogClient)"]
            ODB["OrdersDbContext"]
        end
        SW["OpenAPI + Swagger UI<br/>(FastEndpoints.Swagger / NSwag)"]
        HC["/health"]
    end

    subgraph Docker["Docker: postgres:16 (host port 5433)"]
        direction TB
        S1[("schema: catalog<br/>categories · products")]
        S2[("schema: orders<br/>orders · order_items")]
    end

    Client -->|HTTP JSON| MW
    MW --> CE
    MW --> OE
    CE --> CDB
    OE --> OS
    OS --> CC
    CC -->|method call today,<br/>HTTP in Week 3| SS
    SS --> CDB
    OS --> ODB
    CDB --> S1
    ODB --> S2
    HC -.checks.-> CDB
    HC -.checks.-> ODB
```

**The one rule that shapes everything:** Orders never touches Catalog's tables or classes directly.
It asks Catalog through `ICatalogClient`. Separate schemas, separate DbContexts, separate migration
history tables. So in Week 3 each module can become its own service with its own database, and
`OrderService` doesn't change (ADR-001).

---

## 2. Inside a request: layers

```mermaid
flowchart TB
    R["HTTP request"] --> P["Pipeline: UseExceptionHandler → UseStatusCodePages → routing"]
    P --> V{"Validation<br/>Catalog: ValidationFilter&lt;T&gt; (FluentValidation)<br/>Orders: FastEndpoints Validator&lt;T&gt;"}
    V -- invalid --> E400["400 ValidationProblemDetails<br/>(all field errors, camelCase, traceId)"]
    V -- valid --> H["Endpoint / handler (thin)<br/>bind input → call one service → map result to HTTP"]
    H --> S["Service: use-case logic<br/>(OrderService, StockService)<br/>returns result objects for expected outcomes"]
    S --> D["Domain entities: business rules<br/>(Product, Order, OrderItem)"]
    S --> EF["EF Core DbContext<br/>(AsNoTracking + projections for reads)"]
    EF --> DB[("PostgreSQL<br/>check constraints · unique indexes")]
    H --> OUT["200/201 DTO · 404 · 409 ProblemDetails"]
```

| Layer | Responsibility | Never does |
|---|---|---|
| Endpoint | HTTP in/out, status codes | Business rules, SQL |
| Validator | Shape of input, all errors at once | Database lookups |
| Service | Use case: coordinate modules, transactions, compensation | Know about HTTP |
| Entity | Invariants (price > 0, valid status moves) | Know about the database |
| DbContext | Mapping, queries, saving | Business decisions |
| Database | Last line of defence: constraints, unique indexes | — |

---

## 3. Data model

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : "has (FK, ON DELETE RESTRICT)"
    ORDERS ||--|{ ORDER_ITEMS : "has (FK, ON DELETE CASCADE)"
    PRODUCTS ||..o{ ORDER_ITEMS : "product_id only, NO FK (other module)"

    CATEGORIES {
        uuid id PK
        citext name UK "case-insensitive unique"
        timestamptz created_at
    }
    PRODUCTS {
        uuid id PK
        varchar sku UK "upper-case, 3-32"
        varchar name "trigram GIN index"
        text description "nullable"
        numeric price "10,2 · CHECK price > 0"
        int stock_quantity "CHECK >= 0"
        uuid category_id FK
        varchar image_url "nullable"
        bool is_active "soft delete"
        timestamptz created_at
        timestamptz updated_at
    }
    ORDERS {
        uuid id PK
        varchar order_number UK "SL-yyyyMMdd-XXXXXX"
        varchar customer_id "owner"
        varchar status "stored as text"
        numeric total_amount "12,2 · CHECK >= 0"
        timestamptz created_at
        timestamptz updated_at
    }
    ORDER_ITEMS {
        uuid id PK
        uuid order_id FK
        uuid product_id "snapshot, no FK"
        varchar sku "snapshot"
        varchar product_name "snapshot"
        numeric unit_price "snapshot · CHECK > 0"
        int quantity "CHECK > 0"
        numeric line_total
    }
```

### 3.1 Database objects

| Schema | Object | Purpose |
|---|---|---|
| `catalog` | `categories`, `products` | Catalog module tables |
| `catalog` | `__ef_migrations_history` | Catalog's own migration log |
| `orders` | `orders`, `order_items` | Orders module tables |
| `orders` | `__ef_migrations_history` | Orders' own migration log (independent of Catalog) |
| database | extension `citext` | Case-insensitive text: "Books" = "books" for unique category names |
| database | extension `pg_trgm` | Trigram matching: fast `ILIKE '%term%'` product search |

| Index (all named explicitly) | Kind | Speeds up / guarantees |
|---|---|---|
| `ix_products_sku` | unique B-tree | Duplicate SKU impossible, even under concurrency |
| `ix_categories_name` | unique B-tree on citext | Duplicate category name impossible, ignoring case |
| `ix_products_category_id` | B-tree | Category filter, product counts |
| `ix_products_is_active_name` | B-tree (2 cols) | Default list: active products by name |
| `ix_products_name_trgm` | GIN `gin_trgm_ops` | `ILIKE '%mou%'` search |
| `ix_orders_order_number` | unique B-tree | Order number lookups, collision guard |
| `ix_orders_customer_id_created_at` | B-tree, `created_at DESC` | "My orders, newest first" |
| `ix_order_items_order_id` | B-tree | Loading an order's lines (FK) |
| `ix_order_items_product_id` | B-tree | "Which orders contain product X?" |

| Migration | Context | What it does |
|---|---|---|
| `InitialCatalog` | CatalogDbContext | Schema, citext, tables, checks, FK, 4 indexes |
| `AddProductNameTrigramIndex` | CatalogDbContext | pg_trgm + GIN index on `products.name` |
| `AddProductSkuTrigramIndex` | CatalogDbContext | GIN index on `products.sku`, so search can use both indexes |
| `InitialOrders` | OrdersDbContext | Schema, tables, checks, FK (cascade), 4 indexes |

Seed data (Development only, idempotent): 5 categories, 50 demo products + 2,000 generated ones, deliberately including stock 0
and stock 1–5 so "Out of stock" and "Only N left" can be demoed.

---

## 4. Key flow: placing an order

```mermaid
sequenceDiagram
    autonumber
    actor U as Shopper
    participant E as PlaceOrderEndpoint
    participant OS as OrderService
    participant CC as ICatalogClient
    participant SS as StockService
    participant C as catalog.products
    participant O as orders.orders

    U->>E: POST /api/orders {items:[{productId, quantity}]}  (no prices)
    E->>E: PlaceOrderValidator (1-20 lines, qty 1-100)
    E->>OS: PlaceOrderAsync(lines)
    OS->>OS: merge duplicate products
    OS->>CC: ReserveStockAsync(lines)
    CC->>SS: ReserveAsync(lines)
    SS->>C: BEGIN
    loop each line
        SS->>C: UPDATE ... SET stock = stock - qty WHERE id = @id AND stock >= qty
    end
    alt every line updated 1 row
        SS->>C: COMMIT
        SS-->>OS: Reserved + current names and PRICES
        OS->>O: INSERT order + items (snapshots), status Pending
        alt save OK
            OS-->>E: Placed
            E-->>U: 201 Created + Location
        else save fails
            OS->>CC: ReleaseStockAsync (compensation)
            OS-->>E: exception
            E-->>U: 500 ProblemDetails (traceId)
        end
    else any line updated 0 rows
        SS->>C: ROLLBACK (nothing reserved)
        SS-->>OS: InsufficientStock + shortages
        E-->>U: 409 insufficient_stock + shortages
    end
```

## 5. Order status rules

```mermaid
stateDiagram-v2
    [*] --> Pending : placed
    Pending --> Confirmed : admin (Week 3)
    Confirmed --> Shipped : admin (Week 3)
    Shipped --> Delivered : admin (Week 3)
    Pending --> Cancelled : shopper (stock released)
    Confirmed --> Cancelled : admin (Week 3)
    Delivered --> [*]
    Cancelled --> [*]
```

Rules live in `Order.CanTransition` (pure C#, unit tested). Cancel uses an atomic
`UPDATE ... WHERE status = 'Pending'`, so two clicks can't release stock twice.

---

## 6. API surface (Week 1)

| Method | Route | Style | Outcomes |
|---|---|---|---|
| GET | `/api/products?search&categoryId&minPrice&maxPrice&sort&page&pageSize` | Minimal API | 200 paged · 400 |
| GET | `/api/products/{id}` | Minimal API | 200 · 404 |
| POST | `/api/products` | Minimal API | 201 + Location · 400 · 409 duplicate_sku |
| GET | `/api/categories` | Minimal API | 200 (with active product counts) |
| POST | `/api/orders` | FastEndpoints | 201 · 400 · 404 products_not_found · 409 insufficient_stock |
| GET | `/api/orders?page&pageSize` | FastEndpoints | 200 paged (mine only) |
| GET | `/api/orders/{id}` | FastEndpoints | 200 · 404 (also for other users' orders) |
| POST | `/api/orders/{id}/cancel` | FastEndpoints | 200 · 404 · 409 order_not_cancellable |
| GET | `/health` | Health checks | Healthy / Unhealthy (both DbContexts) |

Every error body is **ProblemDetails** with a `traceId`; validation errors share one shape across both modules.

---

## 7. Technology inventory: what, and which problem it solves

### 7.1 Platform and tools

| Tool | Version | Why it's here / problem it solves |
|---|---|---|
| .NET SDK + .NET 10 runtime | SDK 10 or later, target `net10.0` | LTS until Nov 2028. The plan said .NET 8, whose support ended 10 Nov 2026 (ADR-009) |
| ASP.NET Core | 10 | Web host, DI, middleware, configuration, logging |
| C# `latest` | — | Records, pattern matching, primary constructors, collection expressions |
| PostgreSQL | 16 (Docker) | GCP-friendly open-source DB; `ILIKE`, `citext`, `pg_trgm`, `timestamptz` |
| Docker Desktop + Compose | — | One command for the same DB everywhere; no local install. Host port **5433** avoids clashing with a locally installed Postgres |
| `psql` (inside the container) | — | Inspect schemas, tables, stock changes during the demo |
| `dotnet-ef` | 10.x | Create and apply EF Core migrations |
| `dotnet user-secrets` + `.env` | — | Connection string and DB password stay out of the repo |
| Git + GitHub + `gh` | — | Feature branches, protected main, PR review |
| Swagger UI | — | Interactive API docs; the demo tool |

### 7.2 NuGet packages (versions pinned centrally in `Directory.Packages.props`)

| Package | Version | Used in | Problem it solves |
|---|---|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | API | EF Core provider: LINQ → PostgreSQL SQL, `ILike`, trigram/GIN index config |
| `Microsoft.EntityFrameworkCore` (via Npgsql) | 10.0.16 | API | ORM: DbContext, change tracking, migrations, `ExecuteUpdateAsync` for atomic stock updates |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.16 | API (design-time only) | Lets `dotnet ef` create migrations; not shipped |
| `EFCore.NamingConventions` | 10.0.1 | API | `StockQuantity` → `stock_quantity`, so raw SQL never needs quoted identifiers |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 10.0.16 | API | `/health` reports Unhealthy if either DbContext can't reach the DB |
| `FastEndpoints` | 8.3.0 | API (Orders) | REPR endpoints, built-in validation, secure-by-default (plan requirement, compared with minimal APIs) |
| `FastEndpoints.Swagger` | 8.3.0 | API | OpenAPI for **both** FastEndpoints and minimal APIs (Swashbuckle can't see FastEndpoints) |
| `FluentValidation` + `.DependencyInjectionExtensions` | 12.1.1 | API | Readable, testable validation rules; DI registration for the Catalog validators |
| `Microsoft.NET.Test.Sdk` | 17.12.0 | Tests | Test host for `dotnet test` |
| `MSTest.TestFramework` + `MSTest.TestAdapter` | 3.6.4 | Tests | Test framework named in the plan |
| `NSubstitute` | 5.3.0 | Tests | Fakes for `ICatalogClient`, `ICurrentUser`, clock, order numbers |
| `Microsoft.EntityFrameworkCore.InMemory` | 10.0.16 | Tests | Fast service tests without PostgreSQL (limits noted in §9) |

Built-in .NET features doing real work (no package): `TimeProvider` (testable UTC clock),
`ProblemDetails` + `IExceptionHandler`, `[GeneratedRegex]` (SKU rule), `[LoggerMessage]`
(high-performance logging), `RandomNumberGenerator` (order numbers), options pattern with `ValidateOnStart`.

### 7.3 Repository conventions

| Convention | Problem it solves |
|---|---|
| `Directory.Build.props`: nullable on, **warnings as errors**, analyzers `latest-recommended` | Bugs and style drift fail the build, not the review |
| `.editorconfig` | One code style; generated migrations excluded |
| Central Package Management | One version per package for the whole solution |
| One type per file, comments on every class/method | Easy to review and to explain in the demo |
| `CLAUDE.md` | Rules AI assistants must follow in this repo |
| PR template + Conventional Commits | Consistent reviews and history |
| `docs/ai-assisted.md` | Ground rule 6: transparent record of AI use |

---

## 8. Where the architecture goes next (planned, not built)

```mermaid
flowchart LR
    subgraph Browser
        Shell["Shell app (React)<br/>layout · auth · cart · orders"]
        Remote["Catalog remote (React)<br/>Module Federation"]
    end
    GW["YARP gateway<br/>+ dev JWT token endpoint"]
    CAT["Catalog service"]
    ORD["Orders service"]
    CDB[("catalogdb")]
    ODB[("ordersdb")]
    R[("Redis cache")]
    AH["Aspire AppHost<br/>one-command run + dashboard"]

    Shell --> GW
    Remote --> GW
    GW --> CAT
    GW --> ORD
    ORD -->|HttpCatalogClient + resilience| CAT
    CAT --> CDB
    CAT --> R
    ORD --> ODB
    AH -.starts.-> GW & CAT & ORD & CDB & ODB & R
```

Week 2 adds the React UI on top of today's API. Week 3 moves each module into its own service;
`InProcessCatalogClient` becomes `HttpCatalogClient`, and that is the only change `OrderService` needs.

---

## 9. Known gaps and trade-offs (stated on purpose)

| Gap | Why it's acceptable now | Plan |
|---|---|---|
| A crash between "stock reserved" and "order saved" leaks the reservation | Compensation covers save failures; a process crash in that window is rare | Outbox / saga (discussed, out of 4-week scope) |
| No authentication; one demo shopper, admin endpoints open | Week 1 scope; FastEndpoints endpoints use `AllowAnonymous()` explicitly | JWT + roles in Week 3 |
| Service tests use EF InMemory (no SQL, constraints, transactions, `ExecuteUpdate`) | Fast tests for service logic | Integration tests on real PostgreSQL (Testcontainers) in Week 3, including "two orders for the last item" |
| Product edit/delete + optimistic concurrency (T1.20) | "Should have"; moved to protect the Thursday deadline | Week 3 |
| Both modules share one database (separate schemas) | Simpler to run and debug | Separate databases in Week 3 |
| Order numbers are random | 16.7M combinations per day; unique index catches a collision | Fine for this scope |
