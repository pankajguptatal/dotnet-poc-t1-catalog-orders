# Week 1 · Wed · T1.17–T1.22: Search, validation, safe stock updates, the Orders model

> Time box: **45 minutes** reading, then review today's code with this note open.
> Builds on Tuesday's REST and EF Core notes.

---

## 1. Building a search query step by step (T1.18)

### 1.1 The idea: compose, then execute once
An `IQueryable` is a **recipe**, not a dish. Each `.Where(...)` adds a line to the recipe; nothing
is cooked (no SQL runs) until you call `CountAsync` / `ToListAsync`. So optional filters are just
`if` statements:

```csharp
IQueryable<Product> products = db.Products.AsNoTracking();     // recipe: "active products" (query filter)

if (!string.IsNullOrWhiteSpace(query.Search)) products = products.Where(/* name or SKU contains term */);
if (query.CategoryId is not null)              products = products.Where(p => p.CategoryId == query.CategoryId);
if (query.MinPrice is not null)                products = products.Where(p => p.Price >= query.MinPrice);
if (query.MaxPrice is not null)                products = products.Where(p => p.Price <= query.MaxPrice);

var total = await products.CountAsync(ct);                     // SQL #1: SELECT count(*) ... WHERE <all filters>
var items = await products.OrderBy(...).ThenBy(p => p.Id)
                          .Skip((page - 1) * pageSize).Take(pageSize)
                          .Select(p => new ProductSummaryDto(...))
                          .ToListAsync(ct);                    // SQL #2: SELECT ... ORDER BY ... LIMIT ... OFFSET ...
```

Real-world picture: an online shop's filter sidebar. Each ticked box adds one condition; the shop
runs one search with all of them, not one search per box.

### 1.2 Sorting from user input: whitelist, never string-build
The client sends `sort=-price`. We map it with a `switch` to a **known** expression. We never build
`ORDER BY` text from input: that would be an SQL-injection door. Unknown values are rejected by the
validator with 400 (`ProductSortOptions.All` lists what's allowed).

### 1.3 The `LIKE` wildcard trap (a real bug most people ship)
`ILIKE '%term%'` treats `%` and `_` in the **user's text** as wildcards too. A shopper searching
`100%` would match "100 anything", and `_` matches any single character.
Fix: **escape** the user's text before wrapping it in `%...%`, and tell PostgreSQL the escape
character. That's `Common/LikePattern.cs`:

```csharp
var pattern = LikePattern.Contains("100%");          // → "%100\%%"
products.Where(p => EF.Functions.ILike(p.Name, pattern, LikePattern.EscapeCharacter));
```

### 1.4 Name *or* SKU
`ILIKE` on name (case-insensitive) **or** `LIKE` on SKU after upper-casing the term (SKUs are
stored upper-case). Searching "kb-1" finds `KB-1...`.

---

## 2. Making search fast: indexes and `EXPLAIN ANALYZE` (T1.17)

### 2.1 Why a normal index can't help `%term%`
A B-tree index is sorted, like a phone book. "Names starting with `Wir`" → jump straight there.
"Names **containing** `mou` anywhere" → the phone book's order doesn't help; you read every entry
(a **sequential scan**).

### 2.2 Trigram index
`pg_trgm` cuts text into 3-letter pieces: "mouse" → `  m`, ` mo`, `mou`, `ous`, `use`, `se `.
A **GIN** index maps each piece to the rows containing it, like a book's back index that lists
every page where a word appears. Searching `%mou%` looks up the pieces of "mou" and checks only
those rows.

```csharp
modelBuilder.HasPostgresExtension("pg_trgm");                                   // CatalogDbContext
builder.HasIndex(p => p.Name).HasMethod("gin").HasOperators("gin_trgm_ops");   // ProductConfiguration
```

### 2.3 Prove it with `EXPLAIN ANALYZE`
`EXPLAIN ANALYZE` runs a query and shows **how** PostgreSQL executed it and how long each step took.

```sql
EXPLAIN ANALYZE SELECT id, name FROM catalog.products WHERE name ILIKE '%mou%';
```

| You see | Meaning |
|---|---|
| `Seq Scan on products` | Read every row |
| `Bitmap Index Scan on ix_products_name_trgm` | Used the trigram index |
| `Execution Time: 0.08 ms` | Real time taken |

**Honest note for the demo:** with only 50 rows, PostgreSQL will often still choose a Seq Scan:
reading 50 rows is faster than using any index. The planner is cost-based. To *see* the index
used, run `SET enable_seqscan = off;` first (session only), or explain that it kicks in as the
table grows. Knowing *why* the planner ignores an index is a strong interview answer.

---

## 3. Validation with FluentValidation and an endpoint filter (T1.18, T1.19)

### 3.1 Why FluentValidation
Rules live in one class per request, readable like a checklist, and testable on their own:

```csharp
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().Must(Product.IsValidSku).WithMessage("SKU must be 3-32 characters: letters, digits and dashes.");
        RuleFor(x => x.Price).GreaterThan(0).LessThanOrEqualTo(Product.MaxPrice).PrecisionScale(10, 2, ignoreTrailingZeros: true);
        // ...
    }
}
```

`Product.IsValidSku` is the **same rule** the domain constructor uses: one source of truth, so the
validator and the entity can never disagree.

### 3.2 Where validation runs: the endpoint filter
`Common/ValidationFilter<T>` sits between model binding and your handler:

```
request → bind JSON to CreateProductRequest → ValidationFilter<CreateProductRequest> → handler
                                                    │
                                                    └─ invalid? return 400 ValidationProblem, handler never runs
```

```csharp
group.MapPost("/", CreateProductAsync)
     .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
     .ProducesValidationProblem();          // tells Swagger a 400 with field errors can happen
```

Details worth explaining:
- The filter finds the argument of type `T` among the handler's arguments, so one filter works for every endpoint.
- **All** errors are returned at once, grouped by field.
- Field names are converted to **camelCase** (`stockQuantity`, not `StockQuantity`) so they match the JSON the UI sent. Small detail, big UX difference in Week 2.
- The same filter validates the **query-string** object for search (`[AsParameters] ProductQuery`).

### 3.3 Validators can use DI
`ProductQueryValidator` takes `IOptions<CatalogOptions>` in its constructor, so "page size ≤ 50"
comes from configuration, not a hard-coded number.

---

## 4. Turning database errors into the right status (T1.19)

```csharp
try { await db.SaveChangesAsync(ct); }
catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
{
    return TypedResults.Problem(..., statusCode: 409, extensions: { ["code"] = "duplicate_sku" });
}
```

- `when (...)` is an **exception filter**: the catch runs only for that exact case; anything else
  still reaches the global exception handler (500).
- Why not check "does this SKU exist?" first? You can (nicer for most cases), but two requests can
  both check "no" and both insert. The unique index is the only guarantee, so we must handle 23505
  anyway; then the pre-check is just extra code. **Catching the constraint violation is the race-free pattern.**

---

## 5. The race condition at the heart of ordering (T1.22)

### 5.1 The bug
Mechanical Keyboard: stock **1**. Two shoppers click "Place order" at the same moment.

```
Shopper A: SELECT stock → 1  ✔ enough           Shopper B: SELECT stock → 1  ✔ enough
Shopper A: UPDATE stock = 0                      Shopper B: UPDATE stock = 0
→ Two orders, one keyboard. Someone gets an apology email.
```

"Read, check in C#, then write" has a gap between the read and the write. This is called a
**check-then-act** race, and it's the classic overselling bug in e-commerce (and double-booking in
cinema/flight seats).

### 5.2 The fix: check and change in ONE atomic statement
```sql
UPDATE catalog.products
SET    stock_quantity = stock_quantity - 1, updated_at = now()
WHERE  id = @id AND is_active AND stock_quantity >= 1;   -- the check is part of the UPDATE
```
PostgreSQL locks the row while updating. The second shopper's UPDATE waits, then re-checks
`stock_quantity >= 1` against the **new** value (0), matches **0 rows**, and we know they're short.
No gap, no oversell. The `CHECK (stock_quantity >= 0)` constraint is the extra safety net.

In EF Core 8 this is `ExecuteUpdateAsync`: an UPDATE that runs directly in the database
without loading entities:

```csharp
var updatedRows = await db.Products
    .Where(p => p.Id == line.ProductId && p.StockQuantity >= line.Quantity)
    .ExecuteUpdateAsync(s => s
        .SetProperty(p => p.StockQuantity, p => p.StockQuantity - line.Quantity)
        .SetProperty(p => p.UpdatedAt, now), ct);

if (updatedRows == 0) { /* not enough stock for this line */ }
```

### 5.3 Several lines: all or nothing
An order for a keyboard **and** a mouse must not reserve the keyboard if the mouse is out. So all
the UPDATEs run inside **one transaction**; if any line comes back with 0 rows, we roll back the
whole transaction and report every short line at once.

```csharp
await using var transaction = await db.Database.BeginTransactionAsync(ct);
// ... one conditional UPDATE per line, collect shortages ...
if (shortages.Count > 0) { await transaction.RollbackAsync(ct); return Insufficient(shortages); }
await transaction.CommitAsync(ct);
```

### 5.4 Merging duplicate lines
`[{keyboard, 1}, {keyboard, 1}]` is treated as `{keyboard, 2}` before checking. Otherwise each line
alone would pass with stock 1.

---

## 6. Module boundaries: Orders talks to Catalog through an interface (T1.22)

```
Orders module                                  Catalog module
OrderService ──► ICatalogClient ──► InProcessCatalogClient ──► StockService ──► catalog.products
                       ▲
                       └── Week 3: HttpCatalogClient ──HTTP──► Catalog service
```

- Orders never touches `CatalogDbContext` or catalog tables directly.
- `ICatalogClient` is defined **by Orders** (the consumer says what it needs), implemented today
  **in-process**, and in Week 3 by an HTTP client. One DI line changes; `OrderService` doesn't.
- Real-world picture: a restaurant's waiter (Orders) asks the kitchen (Catalog) "do we have 2
  keyboards?" through the order window (the interface). The waiter never walks into the kitchen.
  Later the kitchen moves to another building (Week 3 microservice); the waiter now phones the order in
  (HTTP), but still asks the same question.
- Weeks 1–2 shortcut: Orders reuses Catalog's stock **contract** records (`StockLine`, `StockReservationResult`).
  In Week 3 the Orders service gets its own copies, because separate services don't share assemblies.

---

## 7. The Orders domain model (T1.21)

### 7.1 Order is an aggregate
An **aggregate** is a group of objects changed together through one "root". `Order` is the root;
`OrderItem`s belong to it and are only created and changed through the order. You never save an
`OrderItem` on its own.

```csharp
public sealed class Order
{
    private readonly List<OrderItem> _items = [];                 // the real list, private
    public IReadOnlyCollection<OrderItem> Items => _items;        // outside code can read, not add/remove
    ...
}
```

EF Core fills `_items` directly (it finds the `_items` **backing field** by naming convention and we
configure `UsePropertyAccessMode(Field)`), so encapsulation and persistence both work.

### 7.2 Snapshots: why the order stores name and price
`OrderItem` copies `ProductName`, `Sku` and `UnitPrice` at the moment of purchase. If the keyboard
costs ₹3,499 today and ₹2,999 next week, your invoice from today must still say ₹3,499. Every
real shop works this way; it's also why `order_items.product_id` has **no foreign key** to
`products`: they're in different modules (and from Week 3, different databases).

### 7.3 The status state machine lives in the entity
```csharp
public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
{
    (OrderStatus.Pending, OrderStatus.Confirmed) => true,
    (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
    (OrderStatus.Shipped, OrderStatus.Delivered) => true,
    (OrderStatus.Pending or OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
    _ => false
};
```
Pure C#, no database: trivial to unit test (see `OrderTests`). The service asks `CanTransition`
first and returns 409; `ChangeStatus` throws if someone skips that check (a bug, so an exception).

### 7.4 Status stored as text
`HasConversion<string>()` stores `"Pending"` instead of `0`. Readable in psql, and reordering the
enum can never silently change old orders' meaning.

---

## 8. Self-check

1. Why does the search code call `.Where` inside `if` blocks instead of writing one big expression?
2. What goes wrong if a shopper searches for `50%` without escaping?
3. Your trigram index exists but `EXPLAIN` shows `Seq Scan`. Is the index broken?
4. Why catch the unique-violation error instead of only checking "does the SKU exist?" first?
5. Explain the overselling race in two sentences, and how the conditional UPDATE fixes it.
6. Why does stock reservation run in a transaction?
7. Why does `OrderItem` store `UnitPrice` instead of reading the product's current price?
8. Who defines `ICatalogClient`, Orders or Catalog, and why?
9. Why is `Items` an `IReadOnlyCollection` backed by a private `List`?
10. What does the validation filter do differently from validating inside the handler?

<details><summary>Answers</summary>

1. The query is composed lazily; optional filters are added only when present, and one SQL statement runs at the end.
2. `%` acts as a wildcard: "50 anything" matches. Escape `%`, `_` and the escape char itself.
3. Not necessarily: with tiny tables the cost-based planner prefers a sequential scan; the index pays off as data grows.
4. Two concurrent requests can both pass the check; only the unique index is atomic, so 23505 must be handled anyway.
5. Two requests read stock 1 and both decrement; the check and the write were separate. A single `UPDATE ... WHERE stock >= qty` checks and writes atomically, so the second one updates 0 rows.
6. So a multi-line order is all-or-nothing: if any line is short, earlier lines' reservations are rolled back.
7. The order must keep the price paid even if the product's price changes later (snapshot).
8. Orders (the consumer) defines what it needs; Catalog's implementation can be swapped (in-process now, HTTP in Week 3).
9. Outside code can't add/remove items and bypass the order's rules; EF still fills the backing field.
10. It runs before the handler for every endpoint it's attached to, returns 400 with all field errors, and keeps handlers free of validation code.
</details>
