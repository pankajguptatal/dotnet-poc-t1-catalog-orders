# Week 1 · Mon · T1.01: Modern C# refresh (.NET 8+)

> Time box: **1 hour**. Goal: confirm you can read and write these features fluently,
> because the ShopLite code uses all of them. Skip: unsafe code, `Span<T>` internals, WinForms/WPF, VB.NET.

**Version check.** ShopLite targets `net8.0`. That target's default language is **C# 12**, but
`Directory.Build.props` sets `<LangVersion>latest</LangVersion>`, so newer *syntax* compiles too.
Features that need **new runtime types** (e.g. C# 13's `System.Threading.Lock`) do not exist on .NET 8.
When unsure, stick to C# 12 features: that is what interviewers for .NET 8 roles expect.

| Feature | Version | Used in ShopLite for |
|---|---|---|
| Records, `with` | C# 9–10 | DTOs, requests, responses |
| `init`, `required` | C# 9 / 11 | Request objects that must be fully populated |
| Pattern matching, switch expressions | C# 8–11 | Mapping results to HTTP status, status rules |
| Nullable reference types | C# 8 | Everywhere (warnings are errors in this repo) |
| async/await + `CancellationToken` | C# 5+ | Every endpoint and DB call |
| LINQ (`IEnumerable` vs `IQueryable`) | C# 3+ | EF Core queries |
| Primary constructors (classes) | C# 12 | Services with injected dependencies |
| Collection expressions `[...]` | C# 12 | Seed data, test data |
| File-scoped namespaces, global usings, raw strings | C# 10–11 | Every file |

---

## 1. Records

A **record** is a type whose identity is its *data*. The compiler generates value-based
`Equals`/`GetHashCode`, `ToString()`, a deconstructor (for positional records) and support for `with`.

```csharp
// Positional record: properties are public init-only, generated from the parameter list
public sealed record ProductSummaryDto(Guid Id, string Sku, string Name, decimal Price, string StockStatus);

var a = new ProductSummaryDto(id, "KB-1", "Keyboard", 3499m, "InStock");
var b = new ProductSummaryDto(id, "KB-1", "Keyboard", 3499m, "InStock");

Console.WriteLine(a == b);            // True  → value equality (a class would print False)
Console.WriteLine(a);                 // ProductSummaryDto { Id = ..., Sku = KB-1, ... }

var discounted = a with { Price = 2999m };   // non-destructive copy: a is unchanged
var (pid, sku, _, price, _) = a;             // deconstruction
```

Nominal record (properties written out) when you want validation attributes or comments per property:

```csharp
public sealed record CreateProductRequest
{
    public required string Sku { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required decimal Price { get; init; }
    public required int StockQuantity { get; init; }
    public required Guid CategoryId { get; init; }
}
```

- `init` → settable only during object initialisation; immutable afterwards.
- `required` → the compiler forces callers to set it (`new CreateProductRequest { ... }` fails to compile if one is missing). JSON deserialisation in .NET 8 also honours `required`.

**`record struct`** is the value-type version (stack-allocated, copied on assignment). Use for tiny values like `readonly record struct Money(decimal Amount, string Currency)`.

**When NOT to use records:** EF Core **entities**. Entities have identity by `Id` and change over
time (stock goes down, status changes); value equality and `with` copies fight EF's change tracker.
ShopLite rule: **records for DTOs/messages, classes for entities.**

**Gotcha:** equality is shallow for collections. Two records holding `List<int>` with the same
items are *not* equal, because `List<T>` compares by reference.

---

## 2. Pattern matching and switch expressions

Patterns let you test the *shape* of a value and pull data out of it in one expression.

```csharp
// Switch expression + relational patterns → stock status label (US-01)
static string StockStatus(int stock) => stock switch
{
    0          => "Out of stock",
    <= 5       => $"Only {stock} left",
    _          => "In stock"
};

// Property patterns + logical patterns (and / or / not)
static bool CanCancel(Order o) => o is { Status: OrderStatus.Pending or OrderStatus.Confirmed };

// Type pattern with designation, and `not null`
if (result is ConflictError { Code: "insufficient_stock" } conflict)
{
    logger.LogWarning("Stock conflict for {Count} products", conflict.Shortages.Count);
}
if (product is not null) { /* ... */ }

// Tuple pattern: order status transitions (TRD §6.2)
static bool IsAllowed(OrderStatus from, OrderStatus to) => (from, to) switch
{
    (OrderStatus.Pending,   OrderStatus.Confirmed) => true,
    (OrderStatus.Confirmed, OrderStatus.Shipped)   => true,
    (OrderStatus.Shipped,   OrderStatus.Delivered) => true,
    (OrderStatus.Pending or OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
    _ => false
};

// List patterns (C# 11)
static string Describe(int[] quantities) => quantities switch
{
    []              => "empty order",
    [var single]    => $"one line, qty {single}",
    [_, _, ..]      => $"{quantities.Length} lines"
};
```

ShopLite use: mapping a service result to an HTTP response.

```csharp
return result switch
{
    { IsSuccess: true }                    => TypedResults.Created($"/api/products/{result.Value!.Id}", result.Value),
    { Error: DuplicateSkuError e }         => TypedResults.Problem(e.Message, statusCode: 409),
    { Error: CategoryNotFoundError e }     => TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["categoryId"] = [e.Message] }),
    _                                      => TypedResults.Problem(statusCode: 500)
};
```

Why it matters: the compiler warns when a switch expression on an enum is not exhaustive, so a
new `OrderStatus` value cannot be forgotten silently (add a `_` arm only when you really mean "everything else").

---

## 3. Nullable reference types (NRT)

With `<Nullable>enable</Nullable>` the compiler tracks whether a reference can be `null`:

```csharp
string name = "Keyboard";     // must never be null
string? description = null;   // may be null; compiler forces a check before use

int len = description.Length;          // ⚠ CS8602: possible null dereference (an ERROR in this repo)
int len2 = description?.Length ?? 0;   // ✅
if (description is not null) { len = description.Length; }   // ✅ flow analysis knows it's safe here
```

The tools:

| Syntax | Meaning |
|---|---|
| `T?` | May be null |
| `x!` | "Trust me, it's not null" (null-forgiving). Use rarely; each one is a claim you must defend in review |
| `??`, `??=` | Default if null; assign if null |
| `[NotNullWhen(true)]` | Tells the compiler an `out` value is non-null when the method returns true |
| `required` | Property must be set in the initializer, so it can be non-nullable without a constructor |

```csharp
public bool TryGetProduct(Guid id, [NotNullWhen(true)] out Product? product) { ... }

if (TryGetProduct(id, out var p))
{
    Console.WriteLine(p.Name);   // no warning: compiler knows p is non-null here
}
```

**EF Core and NRT:** a non-nullable `string Name` becomes `NOT NULL` in the migration; `string? Description`
becomes nullable. So NRT annotations directly shape the database schema. Navigation properties that
EF fills in: `public Category Category { get; private set; } = null!;` is the accepted idiom.

**Important:** NRT is compile-time only. JSON from the client can still contain `null` for a
`string` property, so you still **validate input** (FluentValidation, T1.19).

---

## 4. async/await and cancellation

`async`/`await` frees the thread while waiting for I/O (DB, HTTP), so a web server handles many
more requests with the same threads. It does **not** make code run in parallel by itself.

```csharp
public async Task<ProductDto?> GetAsync(Guid id, CancellationToken ct)
{
    return await db.Products
        .AsNoTracking()
        .Where(p => p.Id == id)
        .Select(p => new ProductDto(p.Id, p.Sku, p.Name, p.Price))
        .FirstOrDefaultAsync(ct);      // thread returns to the pool while Postgres works
}
```

### Rules for ShopLite

1. **Async all the way.** Never block with `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` in request code; it wastes a thread and can deadlock in some contexts.
2. **Pass the `CancellationToken` everywhere.** In minimal APIs, add a `CancellationToken ct` parameter: ASP.NET Core binds it to `HttpContext.RequestAborted`, so if the browser disconnects, the DB query is cancelled too.
3. **No `async void`** except event handlers: exceptions from it crash the process and can't be awaited.
4. **`ConfigureAwait(false)`** is not needed in ASP.NET Core app code (there is no SynchronizationContext). It matters in libraries.
5. **Run independent I/O concurrently with `Task.WhenAll`**, but never on the same `DbContext` (it is not thread-safe).

```csharp
// Two independent HTTP calls in parallel (fine: different clients)
var pricesTask = catalogClient.GetPricesAsync(ids, ct);
var userTask   = userClient.GetAsync(userId, ct);
await Task.WhenAll(pricesTask, userTask);

// ❌ Two queries on the same DbContext at once → InvalidOperationException
await Task.WhenAll(db.Products.CountAsync(ct), db.Categories.CountAsync(ct));
```

**`Task` vs `ValueTask`:** use `Task` by default. `ValueTask` avoids an allocation when the result
is often available synchronously (e.g. a cache hit), but it may be awaited **only once**.

**Cancellation vs timeout:**

```csharp
using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
cts.CancelAfter(TimeSpan.FromSeconds(2));               // our own timeout, still honouring the caller's token
var reservation = await catalogClient.ReserveAsync(request, cts.Token);
```

Cancellation surfaces as `OperationCanceledException`; don't log it as an error when the client went away.

---

## 5. LINQ: and why `IQueryable` matters for EF Core

```csharp
IEnumerable<Product> inMemory = productsList.Where(p => p.Price > 1000);   // runs in C#
IQueryable<Product>  query    = db.Products.Where(p => p.Price > 1000);    // becomes SQL
```

- `IQueryable` builds an **expression tree**; EF Core translates it to SQL when you *materialise*
  (`ToListAsync`, `FirstOrDefaultAsync`, `CountAsync`, `foreach`).
- **Deferred execution:** nothing runs until materialisation, so you can compose a query step by step.
  This is exactly how ShopLite builds the search (US-02):

```csharp
IQueryable<Product> q = db.Products.AsNoTracking();

if (!string.IsNullOrWhiteSpace(search))
    q = q.Where(p => EF.Functions.ILike(p.Name, $"%{search}%") || p.Sku.Contains(search.ToUpper()));
if (categoryId is not null)
    q = q.Where(p => p.CategoryId == categoryId);
if (minPrice is not null) q = q.Where(p => p.Price >= minPrice);
if (maxPrice is not null) q = q.Where(p => p.Price <= maxPrice);

q = sort switch
{
    "price"  => q.OrderBy(p => p.Price),
    "-price" => q.OrderByDescending(p => p.Price),
    "newest" => q.OrderByDescending(p => p.CreatedAt),
    _        => q.OrderBy(p => p.Name)
};

var total = await q.CountAsync(ct);
var items = await q.Skip((page - 1) * pageSize).Take(pageSize)
                   .Select(p => new ProductSummaryDto(p.Id, p.Sku, p.Name, p.Price, p.Category.Name))
                   .ToListAsync(ct);
```

Pitfalls to recognise in review:

| Pitfall | Why it's bad | Fix |
|---|---|---|
| `db.Products.ToList().Where(...)` | Loads the whole table, filters in memory | Filter before materialising |
| Calling your own C# method inside `Where` | EF can't translate it → runtime exception | Use translatable expressions, or `EF.Functions` |
| Enumerating an `IEnumerable` twice | Runs the query (or work) twice | Materialise once with `ToList()` |
| `Skip/Take` without `OrderBy` | Unstable page contents | Always sort before paging |
| Returning entities from APIs | Leaks columns, cycles, N+1 lazy loads | `Select` into DTOs |

---

## 6. Primary constructors (C# 12)

Parameters on the class declaration are in scope in the whole class body: ideal for DI.

```csharp
// Before
public sealed class ProductService
{
    private readonly CatalogDbContext _db;
    private readonly ILogger<ProductService> _logger;
    public ProductService(CatalogDbContext db, ILogger<ProductService> logger)
    {
        _db = db;
        _logger = logger;
    }
}

// After (C# 12)
public sealed class ProductService(CatalogDbContext db, ILogger<ProductService> logger)
{
    public async Task<ProductDto?> GetAsync(Guid id, CancellationToken ct)
    {
        logger.LogDebug("Loading product {ProductId}", id);
        return await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDto(p.Id, p.Sku, p.Name, p.Price))
            .FirstOrDefaultAsync(ct);
    }
}
```

**Interview gotchas:**
- In a **class**, primary-constructor parameters are **not readonly fields**; they are captured
  variables and can be reassigned inside the class (`db = null!;` compiles). In a **record**, they become public properties instead.
- No validation logic in the "constructor": if you need to check arguments (e.g. entity invariants),
  write a normal constructor. That's why ShopLite's `Product` entity uses a regular constructor.
- The repo's `.editorconfig` suggests primary constructors; the naming rule `_camelCase` applies to fields, not to these parameters.

---

## 7. Small features you'll see everywhere

```csharp
// File-scoped namespace (C# 10): one less indentation level
namespace ShopLite.Api.Catalog.Domain;

// Global usings (C# 10) + ImplicitUsings in the csproj: System, System.Linq, System.Threading.Tasks, ... already imported
global using ShopLite.Api.Common;

// Collection expressions (C# 12)
List<string> categories = ["Electronics", "Books", "Home & Kitchen", "Sports", "Stationery"];
int[] none = [];
string[] errors = [..validationErrors, "categoryId is required"];   // spread

// Raw string literals (C# 11): great for SQL or JSON in tests
var json = """
    { "sku": "kb-mech-001", "name": "Mechanical Keyboard", "price": 3499.00 }
    """;

// Target-typed new
Dictionary<string, string[]> problems = new();
```

---

## 8. Self-check (answer without looking, then verify)

1. Two `record` instances with the same property values: `==` returns? What about two classes?
2. Why should EF Core entities *not* be records?
3. Write a switch expression that maps HTTP status 200/201/204 to "ok", 400–499 to "client error", ≥ 500 to "server error".
4. What does `!` do at runtime? (Trick question.)
5. A minimal API handler takes `CancellationToken ct`. Where does the value come from?
6. Why is `.Result` dangerous in request code?
7. `db.Products.Where(p => IsCheap(p))` where `IsCheap` is your own C# method: what happens?
8. In `class OrderService(OrdersDbContext db)`, is `db` a readonly field?
9. `Task` vs `ValueTask`: which is the default and what's the one rule for `ValueTask`?
10. What does `required` add that `init` alone doesn't?

<details><summary>Answers</summary>

1. `true` for records (value equality); `false` for classes (reference equality) unless overridden.
2. Entities have identity by key and mutate over time; value equality and `with` copies confuse change tracking.
3. `status switch { 200 or 201 or 204 => "ok", >= 400 and < 500 => "client error", >= 500 => "server error", _ => "other" }`
4. Nothing: it only silences the compiler warning. No runtime check.
5. ASP.NET Core binds it to `HttpContext.RequestAborted`, cancelled when the client disconnects.
6. It blocks a thread pool thread while waiting (thread starvation under load) and can deadlock where a synchronization context exists.
7. EF Core can't translate it to SQL and throws at runtime (it does not silently evaluate on the client, since EF Core 3.0).
8. No: it's a captured parameter, mutable inside the class.
9. `Task` is the default; a `ValueTask` must be awaited/consumed only once.
10. The compiler forces callers to set the property in the object initializer.
</details>

## Resources (from the plan)
- What's new in C# (12, 13): https://learn.microsoft.com/dotnet/csharp/whats-new/
- Async programming: https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/
