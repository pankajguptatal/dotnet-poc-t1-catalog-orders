# Week 1 · Tue · Code walkthrough: Postgres, EF Core, seed data, first GET endpoints (T1.11–T1.15)

Read this before the Thursday demo. For each file: **what it does**, **the key lines**, and
**the "why" question the mentor may ask**, with a short answer.

---

## 1. The big picture: two journeys through the code

### Journey A: the app starts (`dotnet run`)

```
Program.cs
 1. CreateBuilder            reads appsettings.json, appsettings.Development.json, user-secrets (connection string)
 2. Register services        DbContext, TimeProvider, ProblemDetails, Swagger, health checks...
 3. Build()                  DI container is ready
 4. InitializeCatalogDatabaseAsync   (Development only)
      ├─ MigrateAsync        creates schema "catalog", tables, constraints, indexes (if not there yet)
      └─ CatalogSeeder       inserts 5 categories + 50 products (only if the tables are empty)
 5. Middleware pipeline      exception handler → status code pages → Swagger
 6. Map endpoints            /api/products/{id}, /api/categories, /health
 7. RunAsync                 Kestrel listens on http://localhost:5080
```

### Journey B: one request (`GET /api/products/0b7e...`)

```
Browser / Swagger
   │  GET /api/products/0b7e5c3a-...
   ▼
Kestrel → UseExceptionHandler → UseStatusCodePages → routing
   │  route "/api/products/{id:guid}" matches (the id is a valid Guid)
   ▼
ProductEndpoints.GetProductByIdAsync(id, db, cancellationToken)
   │  DI gives a new CatalogDbContext for this request
   ▼
EF Core translates the LINQ query to SQL:
   SELECT p.id, p.sku, p.name, ..., c.id, c.name
   FROM catalog.products p JOIN catalog.categories c ON c.id = p.category_id
   WHERE p.is_active AND p.id = @id  LIMIT 1
   ▼
PostgreSQL (Docker) returns one row (or none)
   ▼
EF builds a ProductDto → handler returns 200 Ok(dto)   or   404 NotFound
   ▼
JSON response (camelCase, enums as strings); a 404 gets a ProblemDetails body with traceId
```

Keep these two pictures in mind; every file below is one box in them.

---

## 2. Infrastructure: running PostgreSQL

### `docker-compose.yml`
**What:** starts a PostgreSQL 16 container named `shoplite-postgres` on port 5432.

| Part | Meaning |
|---|---|
| `POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?...}` | Read from `.env`. The `:?` means "fail with this message if it's missing": no password is ever written in this committed file |
| `volumes: pgdata:/var/lib/postgresql/data` | Data lives in a Docker volume, so it survives `docker compose down`. `down -v` wipes it |
| `healthcheck: pg_isready` | Docker reports "healthy" only when Postgres actually accepts connections (Week 4: other containers wait for this) |

**Why Docker?** One command, same Postgres version for everyone (you, Vasantha reviewing, the mentor, CI). Nothing installed by hand.

### `.env.example` → `.env`
**What:** the example is committed; your real `.env` (with your password) is git-ignored.
**Why?** Ground rule: no secrets in the repo. The example shows *which* settings exist without their values.

### `ShopLite.Api.csproj`: new packages
| Package | Why |
|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | The EF Core "provider": translates LINQ into PostgreSQL SQL and talks to the server |
| `EFCore.NamingConventions` | `StockQuantity` → `stock_quantity` automatically |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | `/health` can check the database |
| `Microsoft.EntityFrameworkCore.Design` (`PrivateAssets=all`) | Needed only by the `dotnet ef` tool to create migrations; not shipped with the app |

Versions are not in the csproj: they come from `Directory.Packages.props` (Central Package Management).

---

## 3. The data layer: `Catalog/Data/`

### `CatalogDbContext.cs`
**What:** the EF Core "session" for the Catalog module: it knows the `Products` and `Categories` tables.

```csharp
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
```
- **Primary constructor:** DI passes the options (connection string, provider) built in `Program.cs`.

```csharp
public DbSet<Product> Products => Set<Product>();
```
- A **DbSet** is a table you can query (`db.Products.Where(...)`) and add to (`db.Products.Add(...)`).

```csharp
modelBuilder.HasDefaultSchema(Schema);           // every table goes into "catalog"
modelBuilder.HasPostgresExtension("citext");     // enable case-insensitive text type
modelBuilder.ApplyConfigurationsFromAssembly(..., type => type.Namespace == "...Data.Configurations");
```
- **`ApplyConfigurationsFromAssembly` with a filter:** loads `ProductConfiguration` and `CategoryConfiguration`, but **only from the Catalog folder**. On Thursday the Orders module adds its own configurations to the same project; without this filter they'd end up in the Catalog model too.

**Mentor might ask:** *Why one DbContext per module?* → Module boundary (ADR-001). Catalog and Orders have separate schemas, contexts and migrations, so in Week 3 each can become its own service with its own database with almost no code change.

### `Configurations/CategoryConfiguration.cs`
**What:** tells EF how `Category` maps to `catalog.categories`.

| Line | Result in PostgreSQL | Why |
|---|---|---|
| `ToTable("categories")` | table `catalog.categories` | explicit name |
| `Property(c => c.Id).ValueGeneratedNever()` | `id uuid` primary key | our C# constructor already creates the Guid |
| `Property(c => c.Name).HasColumnType("citext")` | `name citext` | "Books" and "books" are equal when compared |
| `HasIndex(c => c.Name).IsUnique()` | unique index `ix_categories_name` | no duplicate categories, ignoring case (because of citext) |

### `Configurations/ProductConfiguration.cs`
**What:** tells EF how `Product` maps to `catalog.products`. The most important file of the day.

| Line | Result in PostgreSQL | Why |
|---|---|---|
| `HasCheckConstraint("ck_products_price_positive", "price > 0")` | `CHECK (price > 0)` | Last line of defence: even buggy code can't store a bad price |
| `HasCheckConstraint(..., "stock_quantity >= 0")` | `CHECK (stock_quantity >= 0)` | Stock can never go negative (the "no overselling" rule) |
| `HasIndex(p => p.Sku).IsUnique()` | unique index on `sku` | Two admins creating the same SKU at the same moment: only one insert wins |
| `Property(p => p.Price).HasPrecision(10, 2)` | `numeric(10,2)` | Exact money; `double` would give ₹0.1 + ₹0.2 = ₹0.30000000000000004 |
| `Property(p => p.Description)` + `string?` | `text NULL` | Nullable reference type → nullable column automatically |
| `Ignore(p => p.StockStatus)` | *(no column)* | It's calculated from stock in C#; storing it could go out of sync |
| `HasOne(p => p.Category).WithMany().HasForeignKey(...).OnDelete(Restrict)` | FK `fk_products_categories_category_id ... ON DELETE RESTRICT` | Can't delete a category that still has products |
| `HasIndex(p => p.CategoryId)` | `ix_products_category_id` | Fast category filter + product counts |
| `HasIndex(p => new { p.IsActive, p.Name })` | `ix_products_is_active_name` | Fast default list "active products sorted by name" |
| `HasQueryFilter(p => p.IsActive)` | *(no DB change)*: EF adds `WHERE is_active` to every query | Soft delete: hidden products disappear everywhere automatically |

**Mentor might ask:** *Validation already checks SKU and price. Why also constraints and a unique index?*
→ Validation is for friendly messages; constraints are the guarantee. Two concurrent requests
can both pass validation, and only the database can stop the second one atomically.

**Mentor might ask:** *Why Restrict, not Cascade?* → Cascade would silently delete all products
of a category, and old orders still refer to them. Restrict forces a deliberate decision.

### `Migrations/` (generated by `dotnet ef migrations add InitialCatalog`)
| File | What it is |
|---|---|
| `2026..._InitialCatalog.cs` | `Up()`: create schema `catalog`, enable `citext`, create both tables with PK, FK, checks and 4 indexes. `Down()`: drop them (undo) |
| `2026..._InitialCatalog.Designer.cs` | Metadata: the model as it was at this migration |
| `CatalogDbContextModelSnapshot.cs` | The *current* model; next time, EF compares your code against this to work out what changed |

You reviewed it: every table, column type and constraint in `Up()` matches the configuration
tables above. That review is exactly what you'd do before production.

`.editorconfig` marks `**/Migrations/*.cs` as generated code, so our strict style rules
(file-scoped namespaces, etc.) don't fail the build on EF's generated files.

### `CatalogSeeder.cs`
**What:** fills an empty catalog with 5 categories and 50 products.

```csharp
if (await db.Categories.AnyAsync(cancellationToken)) { return 0; }   // idempotent: seed only once
var categoriesByName = CategoryNames.ToDictionary(name => name, name => new Category(name, now));
foreach (var (sku, name, price, stock, categoryName, description) in SeedProducts)
    db.Products.Add(new Product(sku, name, price, stock, categoriesByName[categoryName].Id, now, description));
await db.SaveChangesAsync(cancellationToken);                        // one transaction: all 55 rows or none
```

| Detail | Why |
|---|---|
| Data includes stock 0 (4 products) and 1–5 (several) | So the demo shows "In stock", "Only N left" and "Out of stock" |
| Uses the real `Product` constructor | Seed data obeys the same business rules as API data. A bad seed row fails immediately |
| `timeProvider.GetUtcNow()` | PostgreSQL `timestamptz` only accepts UTC; `DateTimeOffset.Now` (IST +05:30) would make Npgsql throw |
| `SeedProducts` is a `static readonly` array of tuples | Data is declared once; no new array allocated per call |

### `CatalogDatabaseInitializer.cs`
**What:** at startup in Development, applies migrations and runs the seeder.

```csharp
await using var scope = app.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
await db.Database.MigrateAsync(cancellationToken);
await CatalogSeeder.SeedAsync(db, timeProvider, cancellationToken);
```

**Mentor might ask:** *Why create a scope by hand?* → DbContext is a **scoped** service (one per
HTTP request). At startup there's no request, so we create a scope ourselves and dispose it after.
Resolving it from the root container would be the captive-dependency mistake from Monday's notes.

**Mentor might ask:** *Why only in Development?* → In production, two app instances starting at the
same time could both try to migrate. There, migrations are a separate, reviewed deployment step.

---

## 4. The API surface: `Catalog/Contracts/` and `Catalog/Endpoints/`

### DTOs: `ProductDto.cs`, `CategoryDto.cs`, `CategoryRefDto.cs`
**What:** the public JSON shapes, as `record`s (immutable, value equality: Monday's notes).

```json
// GET /api/products/{id} → ProductDto
{
  "id": "0b7e5c3a-...", "sku": "EL-KB-001", "name": "Mechanical Keyboard",
  "description": "Blue switches, full size", "price": 3499.00, "stockQuantity": 3,
  "stockStatus": "LowStock",
  "category": { "id": "6f1c...", "name": "Electronics" },
  "imageUrl": null
}
```

**Mentor might ask:** *Why not return the `Product` entity?* → It would leak internal fields
(`isActive`, timestamps), could loop in JSON (Product → Category → ...), and every DB change
would break the API contract that the Week 2 UI is generated from.

### `ProductEndpoints.cs`: `GET /api/products/{id}`

```csharp
group.MapGet("/{id:guid}", GetProductByIdAsync).WithName("GetProductById")...;
```
- `{id:guid}`: route constraint; `/api/products/abc` never reaches the handler (404).
- `WithName`: stable operation id → the Week 2 code generator creates a nicely named hook.

```csharp
public static async Task<Results<Ok<ProductDto>, NotFound>> GetProductByIdAsync(Guid id, CatalogDbContext db, CancellationToken ct)
```
- **Parameters are bound automatically:** `id` from the route, `db` from DI, `ct` from the request (cancelled if the browser disconnects).
- **Return type lists both outcomes:** Swagger shows 200 and 404 without extra attributes.

```csharp
db.Products.AsNoTracking().Where(p => p.Id == id)
   .Select(p => new ProductDto(..., Product.GetStockStatus(p.StockQuantity),
                                new CategoryRefDto(p.Category.Id, p.Category.Name), ...))
   .FirstOrDefaultAsync(ct);
```
| Piece | Why |
|---|---|
| `AsNoTracking()` | Read-only: skip change-tracking bookkeeping |
| `Select` into DTO (projection) | Only needed columns; `p.Category.Name` becomes a JOIN, no `Include` |
| `Product.GetStockStatus(...)` inside `Select` | Allowed in the **final** projection (runs in C# after fetching); would throw inside `Where` |
| Query filter | Inactive products → `null` → 404, for free |
| `product is null ? NotFound() : Ok(product)` | Empty 404 gets a ProblemDetails body from `UseStatusCodePages` |

### `CategoryEndpoints.cs`: `GET /api/categories`
```csharp
db.Categories.AsNoTracking().OrderBy(c => c.Name)
  .Select(c => new CategoryDto(c.Id, c.Name, db.Products.Count(p => p.CategoryId == c.Id)))
  .ToListAsync(ct);
```
- **One SQL query** with a subquery per row for the count (not 1 + 5 queries: no N+1).
- The soft-delete filter applies inside the subquery, so **only active products are counted**.
- Returns `Ok<IReadOnlyList<CategoryDto>>`: callers can't modify the list; an empty list is still `200`.

### `CatalogEndpoints.cs`
**What:** creates the `/api/products` and `/api/categories` route groups and calls the two files
above. `Program.cs` calls just `app.MapCatalogEndpoints()`. Each module owns its routes.

---

## 5. `Program.cs`: what changed today

| Added | What it does |
|---|---|
| `AddDbContext<CatalogDbContext>(...)` | Registers the DbContext (scoped). Reads `ConnectionStrings:ShopLite` from user-secrets; throws a clear message if it's missing |
| `.UseNpgsql(cs, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "catalog"))` | PostgreSQL provider; this module's migration history lives in its own schema (Orders will have its own) |
| `.UseSnakeCaseNamingConvention()` | snake_case table/column names |
| `ConfigureHttpJsonOptions(... JsonStringEnumConverter)` | API sends `"LowStock"` instead of `1` |
| `Configure<Mvc.JsonOptions>(... JsonStringEnumConverter)` | Same for Swagger's schema (Swashbuckle reads the MVC options) |
| `AddHealthChecks().AddDbContextCheck<CatalogDbContext>()` | `/health` returns Unhealthy if Postgres is down |
| `await app.InitializeCatalogDatabaseAsync()` (Development) | Migrate + seed at startup |

---

## 6. Ten-second answers for the demo

| Question | Answer |
|---|---|
| Where does the password live? | `.env` (Docker) and user-secrets (API); both git-ignored / outside the repo |
| How is the schema created? | EF Core migration `InitialCatalog`, applied at startup in Development or with `dotnet ef database update` |
| How do you stop duplicate SKUs? | Validation for the message, a unique index for the guarantee |
| How do you stop negative stock? | Domain constructor + a DB check constraint (and Wednesday: an atomic conditional UPDATE) |
| Why `numeric(10,2)`? | Exact decimal money |
| What happens to a deleted product? | Soft delete: `is_active = false`; the query filter hides it; old orders still reference it |
| Why GUID ids? | Generated in code (no DB round-trip), safe to merge across services, can't be guessed like 1, 2, 3 |
| Why `AsNoTracking`? | Read-only queries don't need change tracking |
| What is the 404 body? | ProblemDetails with a `traceId`, from `UseStatusCodePages` |
