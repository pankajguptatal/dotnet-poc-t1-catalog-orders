# Week 1 · Tue · T1.10: EF Core + PostgreSQL

> Time box: **40 minutes** reading, then build T1.11–T1.15 with this note open.
> Focus: DbContext, migrations, relationships, `AsNoTracking`, projections, pagination, indexes.
> Skip for now: EF6, lazy-loading proxies, raw ADO.NET.

---

## 1. The big picture: what EF Core is

Your C# code thinks in **objects** (`Product`, `Category`). PostgreSQL thinks in **tables and rows**.
They speak different languages. **EF Core is the interpreter** between them (an ORM: Object-Relational Mapper):

```
C#:   db.Products.Where(p => p.Price < 1000).ToListAsync()
          │  EF Core translates (LINQ expression tree → SQL)
          ▼
SQL:  SELECT ... FROM catalog.products AS p WHERE p.price < 1000.0
          │  Npgsql (the PostgreSQL "provider" / driver) sends it over the network
          ▼
PostgreSQL runs it, returns rows → EF Core turns rows back into Product objects
```

The main parts and their everyday equivalents:

| Part | What it is | Everyday picture |
|---|---|---|
| **DbContext** (`CatalogDbContext`) | One working session with the database: queries, change tracking, saving | A **shopping trolley**: you put changes in, nothing is paid until checkout (`SaveChangesAsync`) |
| **DbSet&lt;T&gt;** (`db.Products`) | The table you query and add to | An aisle in the shop |
| **Model** | EF's map of entities → tables, columns, keys, relationships | The shop's floor plan |
| **Provider** (Npgsql) | The driver that speaks PostgreSQL's dialect | The interpreter who knows the local language |
| **Migrations** | C# files that create/change the schema step by step | A building's renovation log: every change, in order, reversible |
| **Change tracker** | Remembers loaded objects and what changed | The cashier's list of items in your trolley |

---

## 2. Why PostgreSQL, and how it differs from SQL Server

PostgreSQL is free, open source, and very common in cloud and microservice stacks (the GCP JD).
If you know SQL Server, most things carry over. The differences that will bite you this week:

| Topic | SQL Server | PostgreSQL | What ShopLite does |
|---|---|---|---|
| Identifier case | Case-insensitive | Unquoted names fold to lower-case; `"Products"` with quotes is case-sensitive | **snake_case** everything (`stock_quantity`) via `UseSnakeCaseNamingConvention()`, so raw SQL never needs quotes |
| Schemas | `dbo` | `public` | Two schemas: `catalog`, `orders` (one per module, ADR-001) |
| Case-insensitive search | `LIKE` (collation-dependent) | `LIKE` is case-**sensitive**; `ILIKE` is insensitive | `EF.Functions.ILike(p.Name, "%mouse%")` |
| Money | `decimal(10,2)` | `numeric(10,2)` | `HasPrecision(10, 2)` on `Price` |
| Date/time with zone | `datetimeoffset` | `timestamptz` (stores **UTC only**) | `DateTimeOffset` **with offset 0**: we use `TimeProvider.GetUtcNow()` |
| Row version | `rowversion` | system column `xmin` | Optimistic concurrency on `xmin` (T1.20) |
| Case-insensitive text type | n/a | `citext` extension | Category name uniqueness ignoring case |

**The `timestamptz` gotcha:** Npgsql refuses to write a `DateTimeOffset` with a non-zero offset
(like IST `+05:30`) into a `timestamptz` column and throws. That's deliberate: Postgres stores UTC
only. Always create times with `timeProvider.GetUtcNow()`, never `DateTimeOffset.Now`.

---

## 3. Running Postgres in Docker (T1.11)

Why Docker? Nobody should install a database by hand to run your demo. One file, one command, same
version on every machine, and `docker compose down -v` wipes it clean.

```yaml
# docker-compose.yml (repo root)
services:
  postgres:
    image: postgres:16
    container_name: shoplite-postgres
    environment:
      POSTGRES_USER: shoplite
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:-shoplite_dev_only}   # dev-only default; override via .env
      POSTGRES_DB: shoplite
    ports:
      - "5432:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data       # data survives container restarts
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U shoplite -d shoplite"]
      interval: 5s
      retries: 10

volumes:
  pgdata:
```

```powershell
docker compose up -d postgres
docker compose ps                                   # STATUS should say "healthy"
docker exec -it shoplite-postgres psql -U shoplite -d shoplite   # SQL prompt: \dn (schemas), \dt catalog.* (tables), \q (quit)
```

Connection string: keep it **out of `appsettings.json`** (it contains a password) and in user-secrets:
```powershell
dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5432;Database=shoplite;Username=shoplite;Password=shoplite_dev_only" --project src/ShopLite.Api
```
(The project already has a `UserSecretsId`, so `init` isn't needed.)

**If port 5432 is taken** (a local Postgres install), map `"5433:5432"` and use `Port=5433`.

---

## 4. The DbContext (T1.12)

```csharp
using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public const string Schema = "catalog";

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("pg_trgm");   // fast ILIKE '%x%' search (Wed, T1.17)
        modelBuilder.HasPostgresExtension("citext");    // case-insensitive text for category names

        // Apply only the Catalog configurations. Orders' configurations live in the same assembly
        // and must NOT end up in this model (module boundary, ADR-001).
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CatalogDbContext).Assembly,
            t => t.Namespace == typeof(CatalogDbContext).Namespace + ".Configurations");
    }
}
```

Registering it in `Program.cs`:
```csharp
builder.Services.AddDbContext<CatalogDbContext>(options => options
    .UseNpgsql(
        builder.Configuration.GetConnectionString("ShopLite"),
        npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogDbContext.Schema))
    .UseSnakeCaseNamingConvention());

builder.Services.AddHealthChecks().AddDbContextCheck<CatalogDbContext>();   // /health now checks the DB
```

Deeper points worth explaining in the demo:
- **Lifetime = scoped**: one DbContext per HTTP request (yesterday's DI note). Not thread-safe; never share across requests.
- **`MigrationsHistoryTable(..., "catalog")`**: EF records applied migrations in a history table.
  By default both `CatalogDbContext` and (Thursday) `OrdersDbContext` would write to the same
  `public.__EFMigrationsHistory`. Giving each module its own history table in its own schema keeps
  them independent, and in Week 3 the schemas move to separate databases without surprises.
- **`DbSet` as `=> Set<T>()`** avoids nullable warnings and needs no setter.

---

## 5. Mapping entities: configurations (T1.12)

Two ways to tell EF how to map: **attributes** on the entity (`[MaxLength(100)]`) or the
**Fluent API** in a configuration class. ShopLite uses Fluent API so the domain classes stay free
of database concerns: `Product` doesn't know it lives in PostgreSQL.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Api.Catalog.Domain;

namespace ShopLite.Api.Catalog.Data.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", t =>
        {
            // The database is the last wall: even a buggy service can't store these
            t.HasCheckConstraint("ck_products_price_positive", "price > 0");
            t.HasCheckConstraint("ck_products_stock_non_negative", "stock_quantity >= 0");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();          // we create Guids in the constructor

        builder.Property(p => p.Sku).HasMaxLength(Product.SkuMaxLength).IsRequired();
        builder.HasIndex(p => p.Sku).IsUnique();                    // the only thing that truly stops duplicate SKUs

        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Description);                       // text, nullable (string?)
        builder.Property(p => p.Price).HasPrecision(10, 2);         // numeric(10,2)
        builder.Property(p => p.ImageUrl).HasMaxLength(Product.ImageUrlMaxLength);

        builder.Ignore(p => p.StockStatus);                         // computed in C#, not a column

        // Relationship: many products → one category
        builder.HasOne(p => p.Category)
               .WithMany()                                          // Category has no Products collection; that's fine
               .HasForeignKey(p => p.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);                  // deleting a category must not wipe its products

        builder.HasIndex(p => p.CategoryId);

        // Soft delete: every normal query silently adds "WHERE is_active"
        builder.HasQueryFilter(p => p.IsActive);

        // Optimistic concurrency on PostgreSQL's built-in xmin column (shadow property, T1.20)
        builder.Property<uint>("Version").IsRowVersion();
    }
}
```

```csharp
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Name)
               .HasMaxLength(Category.NameMaxLength)
               .HasColumnType("citext")                             // "Books" == "books" for comparisons
               .IsRequired();
        builder.HasIndex(c => c.Name).IsUnique();                  // unique, ignoring case, thanks to citext
    }
}
```

### 5.1 How the mapping lines up with the domain you wrote yesterday

| In `Product.cs` | EF needs | Already done? |
|---|---|---|
| `private Product() { }` | A parameterless constructor to create objects from rows (it may be private) | ✅ |
| `{ get; private set; }` | EF sets properties through private setters | ✅ |
| `string? Description` (nullable) | Becomes a nullable column automatically (NRT) | ✅ |
| `Category Category { get; private set; } = null!;` | Navigation EF fills when you `Include` or project through it | ✅ |
| `StockStatus` (computed) | `Ignore` it, otherwise EF tries to make a column | in config |

### 5.2 Explaining the deeper choices
- **`ValueGeneratedNever()`**: by default EF assumes it should generate a Guid key itself. Our
  constructor already does `Guid.NewGuid()`, so we tell EF "the value is always set by the app". This
  avoids EF misreading an existing entity as new when attaching graphs.
- **`DeleteBehavior.Restrict` vs `Cascade`**: Cascade = delete a category and all its products
  vanish (and old orders reference ghosts). Restrict = the DB refuses; the admin must move products
  first. For business data, prefer Restrict.
- **Query filter and admins**: the filter hides inactive products everywhere. An admin screen that
  needs them uses `db.Products.IgnoreQueryFilters()`.
- **Why the unique index if the validator checks SKU?** Two admins submit the same SKU at the same
  moment: both validators see "not taken", both insert. Only the unique index stops the second one.
  Catch it and turn it into a 409 (section 8).

---

## 6. Migrations (T1.13)

A migration is a **recorded, versioned change to the database schema**, written as C#. Like Git for
your tables: every change has a name, an order, an `Up` (apply) and a `Down` (undo). Everyone on the
team (and CI, and production) gets the exact same schema by replaying the log.

```powershell
# create the first migration for the Catalog context
dotnet ef migrations add InitialCatalog `
  --project src/ShopLite.Api `
  --context CatalogDbContext `
  --output-dir Catalog/Data/Migrations

# apply it to the database in docker
dotnet ef database update --project src/ShopLite.Api --context CatalogDbContext

# see the SQL without running it (what a DBA would review for production)
dotnet ef migrations script --project src/ShopLite.Api --context CatalogDbContext --idempotent
```

What gets generated:

| File | Purpose |
|---|---|
| `2026..._InitialCatalog.cs` | `Up()` creates schema, extensions, tables, constraints, indexes; `Down()` drops them |
| `2026..._InitialCatalog.Designer.cs` | Snapshot of the model at that migration (metadata) |
| `CatalogDbContextModelSnapshot.cs` | The *current* model; EF diffs against it to create the next migration |

Rules teams live by:
1. **Read every generated migration before applying.** EF sometimes guesses (e.g. a rename looks
   like drop + add, which loses data).
2. **Never edit or delete a migration that's already applied somewhere shared.** Add a new one instead.
3. **`--context` is required** once you have two DbContexts (Thursday) or EF asks which one.
4. **Applying at startup** (`await db.Database.MigrateAsync()`) is fine **in Development only**. In
   production, run migrations as a deliberate pipeline step (`script --idempotent` or a migration bundle),
   so two app instances starting together don't race to change the schema.

**How does `dotnet ef` find your DbContext?** It builds the project, runs `Program`'s host setup up to
`Build()`, and asks DI for `CatalogDbContext`. So the connection string must be resolvable at
design time (user-secrets work because the environment defaults to Development for the tool) and
`Microsoft.EntityFrameworkCore.Design` must be referenced by the startup project.

Packages to add to `ShopLite.Api.csproj` (versions are already in `Directory.Packages.props`):
```xml
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
<PackageReference Include="EFCore.NamingConventions" />
<PackageReference Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />
```

---

## 7. Querying well

### 7.1 Tracking vs `AsNoTracking`
When EF loads entities normally, the change tracker **keeps a copy** of each one so it can detect
changes at `SaveChanges`. Like a library writing every borrowed book into the loan register.

For **read-only** queries (every GET in ShopLite) that bookkeeping is wasted memory and CPU.
`AsNoTracking()` = "I'm only reading in the library, don't register anything".

```csharp
// read path (GET): no tracking
var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

// write path (PUT): tracking ON, so EF knows what changed
var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
product.SetStock(10, timeProvider.GetUtcNow());
await db.SaveChangesAsync(ct);   // UPDATE catalog.products SET stock_quantity = 10, updated_at = ... WHERE id = ...
```

### 7.2 Projections: fetch only what the screen needs
Loading full entities and then mapping in memory pulls every column. **Projecting** with `Select`
lets EF write SQL that fetches only the columns used, and joins for you:

```csharp
public sealed record CategoryRefDto(Guid Id, string Name);
public sealed record ProductDto(
    Guid Id, string Sku, string Name, string? Description, decimal Price,
    int StockQuantity, StockStatus StockStatus, CategoryRefDto Category, string? ImageUrl);

var dto = await db.Products
    .Where(p => p.Id == id)
    .Select(p => new ProductDto(
        p.Id, p.Sku, p.Name, p.Description, p.Price, p.StockQuantity,
        Product.GetStockStatus(p.StockQuantity),          // C# method: allowed in the FINAL projection only
        new CategoryRefDto(p.Category.Id, p.Category.Name),// EF turns this into a JOIN, no Include needed
        p.ImageUrl))
    .FirstOrDefaultAsync(ct);
```

Two deeper points:
- **Projections are never tracked**, so `AsNoTracking()` is optional with `Select` into DTOs (keep it for clarity).
- **C# methods in the last `Select` are OK; in `Where`/`OrderBy` they are not.** EF can fetch the
  column and run `GetStockStatus` in C# afterwards ("client evaluation" of the final projection).
  In a `Where`, EF would need to translate it to SQL, can't, and throws (yesterday's quiz).

### 7.3 `Include` vs projection, and the N+1 problem
```csharp
// N+1: 1 query for products, then 1 more per product when accessing Category (if lazy loading were on)
foreach (var p in await db.Products.ToListAsync(ct)) Console.WriteLine(p.Category.Name);
```
Imagine a waiter going to the kitchen once per dish instead of once per table. ShopLite doesn't use
lazy loading (the plan says skip it), so `p.Category` would just be `null` here. The fixes:
- `Include(p => p.Category)`: loads full related entities in the same query (use when you need entities, e.g. to modify them).
- **Projection** (`Select` with `p.Category.Name`): loads only the needed columns. **Preferred for reads.**

### 7.4 Counting products per category (today's `GET /api/categories`)
```csharp
var categories = await db.Categories
    .AsNoTracking()
    .OrderBy(c => c.Name)
    .Select(c => new CategoryDto(
        c.Id,
        c.Name,
        db.Products.Count(p => p.CategoryId == c.Id)))     // correlated subquery; query filter still applies (active only)
    .ToListAsync(ct);
```

### 7.5 Pagination in SQL terms
```csharp
var query = db.Products.AsNoTracking().OrderBy(p => p.Name).ThenBy(p => p.Id);   // tie-breaker!
var total = await query.CountAsync(ct);                                        // SELECT count(*) ...
var items = await query.Skip((page - 1) * pageSize).Take(pageSize)             // ... LIMIT 20 OFFSET 40
                       .Select(p => new ProductSummaryDto(/* ... */))
                       .ToListAsync(ct);
```

### 7.6 See the SQL you're generating
- `query.ToQueryString()` returns the SQL as a string (great in a debugger watch window).
- `appsettings.Development.json` already logs `Microsoft.EntityFrameworkCore.Database.Command` at
  Information, so every SQL statement appears in the console. Read them while you build: it's the
  fastest way to learn what EF does.

---

## 8. Saving data: the change tracker and errors

Every tracked entity has a **state**:

| State | Meaning | SQL at `SaveChangesAsync` |
|---|---|---|
| `Added` | New (`db.Products.Add(p)`) | `INSERT` |
| `Unchanged` | Loaded, not modified | nothing |
| `Modified` | Loaded, a property changed | `UPDATE` of the changed columns only |
| `Deleted` | `db.Remove(p)` | `DELETE` (ShopLite soft-deletes instead → `UPDATE is_active`) |

`SaveChangesAsync` wraps **all pending changes in one transaction**: all succeed or none do.
Like checkout: either every item in the trolley is paid, or none.

Turning database errors into the right HTTP status:

```csharp
try
{
    db.Products.Add(product);
    await db.SaveChangesAsync(ct);
}
catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
{
    return TypedResults.Problem($"SKU {product.Sku} already exists.", statusCode: StatusCodes.Status409Conflict);
}
```

| Postgres SqlState | Constant | Means | ShopLite maps to |
|---|---|---|---|
| `23505` | `UniqueViolation` | Duplicate key (SKU, category name) | 409 |
| `23514` | `CheckViolation` | Check constraint failed (price/stock) | 500 (it's a bug if validation let it through) |
| `23503` | `ForeignKeyViolation` | Referenced row missing (bad `categoryId`) | 400 |
| `DbUpdateConcurrencyException` | n/a | Row changed since you loaded it (xmin) | 409 (T1.20) |

---

## 9. Indexes: the index at the back of a book

Without an index, finding "keyboard" means reading every page (a **sequential scan**). An index is
the alphabetical list at the back of the book: jump straight to the page.

| Index (ShopLite) | Kind | Speeds up |
|---|---|---|
| `products.sku` unique | B-tree | Lookup by SKU, and enforces uniqueness |
| `products.category_id` | B-tree | Category filter, FK checks |
| `categories.name` unique (citext) | B-tree | Case-insensitive uniqueness |
| `products.name` with `gin_trgm_ops` | GIN trigram | `ILIKE '%mou%'` searches (tomorrow) |

The trade-off: every index makes **reads faster and writes slower** (each insert must update every
index) and uses disk. Index what you filter, join and sort on, not everything.

A normal B-tree can't help `ILIKE '%mouse%'` (a leading `%` means "could start anywhere"). A
**trigram** index splits text into 3-letter chunks (`mou`, `ous`, `use`) and can. You'll prove
it tomorrow with `EXPLAIN ANALYZE` before and after (T1.17):
```csharp
builder.HasIndex(p => p.Name).HasMethod("gin").HasOperators("gin_trgm_ops");
```

---

## 10. Seed data (T1.14)

Two ways to seed in EF Core:

| | `HasData` in configuration | Seed at startup (ShopLite) |
|---|---|---|
| How | Data baked into migrations | Code runs on startup if tables are empty |
| Pros | Versioned with schema | Uses the domain constructors (invariants apply), any amount of data, easy to change |
| Cons | Needs fixed ids and literal values; every change creates a migration | Must be idempotent; Development only |
| Good for | Reference data that never changes (e.g. country list) | Demo/test data like 50 products |

```csharp
public static class CatalogSeeder
{
    public static async Task SeedAsync(CatalogDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(ct))
        {
            return;                                   // idempotent: run it 100 times, seed once
        }

        var now = clock.GetUtcNow();
        var electronics = new Category("Electronics", now);
        var books = new Category("Books", now);
        // ... Home & Kitchen, Sports, Stationery
        db.Categories.AddRange(electronics, books /* , ... */);

        db.Products.AddRange(
            new Product("EL-MOUSE-001", "Wireless Mouse", 799m, 40, electronics.Id, now, "2.4 GHz, silent clicks"),
            new Product("EL-KB-001", "Mechanical Keyboard", 3499m, 3, electronics.Id, now),   // low stock: "Only 3 left"
            new Product("BK-CLEAN-001", "Clean Code", 450m, 0, books.Id, now)                 // out of stock
            /* ... 50 in total, a mix of in/low/out of stock */);

        await db.SaveChangesAsync(ct);
    }
}
```

Run it in `Program.cs`, **Development only**, after migrations:
```csharp
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();      // DbContext is scoped: create a scope
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await db.Database.MigrateAsync();
    await CatalogSeeder.SeedAsync(db, TimeProvider.System, CancellationToken.None);
}
```

---

## 11. Today's build, step by step

| # | Task | Done when |
|---|---|---|
| T1.11 | `docker-compose.yml` with Postgres; `docker compose up -d postgres`; connection string in user-secrets | `docker compose ps` shows healthy |
| T1.12 | Add EF packages; `Catalog/Data/CatalogDbContext.cs`; `Catalog/Data/Configurations/ProductConfiguration.cs`, `CategoryConfiguration.cs`; register in `Program.cs` | `dotnet build` green |
| T1.13 | `dotnet ef migrations add InitialCatalog ...`; read the migration; `dotnet ef database update` | `\dt catalog.*` in psql lists `products`, `categories` |
| T1.14 | `CatalogSeeder` with 5 categories, 50 products (some stock 0, some ≤ 5); call it in Development | `SELECT count(*) FROM catalog.products;` → 50 |
| T1.15 | `GET /api/products/{id}`, `GET /api/categories` with `TypedResults` | 200 for a real id, 404 ProblemDetails for a random GUID, categories show counts |
| T1.16 | Commit + push | On GitHub |

---

## 12. Self-check

1. In one sentence each: DbContext, DbSet, provider, migration.
2. Why does ShopLite use snake_case names in PostgreSQL?
3. What happens if you save `DateTimeOffset.Now` (IST) into a `timestamptz` column with Npgsql?
4. Why give each DbContext its own migrations history table?
5. When is `AsNoTracking()` the right choice? When is it wrong?
6. Why does `Select(p => Product.GetStockStatus(p.StockQuantity))` work, but `Where(p => Product.GetStockStatus(p.StockQuantity) == StockStatus.InStock)` throws?
7. The validator checks SKU uniqueness. Why do we still need a unique index?
8. Cascade vs Restrict for Category → Products: which and why?
9. What does `HasQueryFilter(p => p.IsActive)` do, and how does an admin see inactive products?
10. Why apply migrations at startup only in Development?

<details><summary>Answers</summary>

1. DbContext: a unit-of-work session with the DB. DbSet: a queryable table. Provider: the DB-specific driver/translator (Npgsql). Migration: a versioned, reversible schema change in C#.
2. Postgres folds unquoted identifiers to lower-case; snake_case avoids needing quotes in every raw SQL statement.
3. Npgsql throws: `timestamptz` only accepts UTC (offset 0). Use `GetUtcNow()`.
4. So the modules' migrations are independent and can move to separate databases (Week 3) without sharing one history table.
5. For read-only queries (all GETs). Wrong when you load an entity to modify and save it: untracked changes are not saved.
6. The final projection may run C# code after fetching columns; a `Where` must be translated to SQL, and EF can't translate your C# method.
7. Two concurrent requests can both pass the validator; only the database constraint is atomic.
8. Restrict: deleting a category shouldn't silently delete products that orders still reference.
9. Adds `WHERE is_active` to every query on `Products`; `IgnoreQueryFilters()` turns it off.
10. Multiple instances starting at once could race on schema changes; production should migrate as a controlled, reviewed step.
</details>

## Resources (from the plan)
- EF Core getting started: https://learn.microsoft.com/ef/core/get-started/overview/first-app
- Npgsql EF Core provider: https://www.npgsql.org/efcore/
- Migrations overview: https://learn.microsoft.com/ef/core/managing-schemas/migrations/
- Efficient querying: https://learn.microsoft.com/ef/core/performance/efficient-querying
