# Week 1 · Tue · T1.09: REST API design + OpenAPI

> Time box: **40 minutes**. Focus: resource naming, HTTP methods, status codes, ProblemDetails,
> validation, paging/filtering, OpenAPI. Skip for now: OData, HATEOAS, gRPC.
> ShopLite's own rules are in [TRD §5](../TRD.md). This note explains the *why* behind them.

---

## 1. What REST really is (in one picture)

Think of a **library**.

- The library has **things** in it: books, members, loans. In REST these are **resources**.
- Every thing has an **address**: shelf 4, row 2. In REST that's a **URL**: `/api/products/0b7e...`.
- You can do a small, fixed set of **actions** to any thing: look at it, add one, replace it,
  change part of it, remove it. In REST these are the **HTTP methods**: `GET`, `POST`, `PUT`, `PATCH`, `DELETE`.
- The librarian doesn't remember you between visits; you show your card every time. In REST
  that's **stateless**: every request carries everything needed (including the auth token in Week 3).

So a REST API is: **nouns in the URL, verbs in the HTTP method, results in the status code.**

```
GET    /api/products/0b7e...      "show me this product"
POST   /api/products              "add a new product to the collection"
PUT    /api/products/0b7e...      "replace this product with this version"
DELETE /api/products/0b7e...      "remove (hide) this product"
```

Why bother following the rules? Because **every tool already understands them**: browsers cache
GETs, proxies retry idempotent calls, the Week 2 code generator builds typed React hooks from them,
and every developer who reads your API guesses correctly how it behaves.

---

## 2. Naming resources

### 2.1 The rules

| Rule | ✅ Good | ❌ Bad | Why |
|---|---|---|---|
| Nouns, not verbs | `GET /api/products` | `GET /api/getProducts` | The method is already the verb |
| Plural collections | `/api/products/{id}` | `/api/product/{id}` | The collection is "products"; one item lives inside it |
| Lower-case, kebab-case | `/api/order-items` | `/api/OrderItems` | URLs are case-sensitive on many servers; consistent = predictable |
| Shallow nesting (max 1 level) | `/api/orders/{id}/items` | `/api/customers/{c}/orders/{o}/items/{i}` | Deep paths break when relationships change |
| Filters in the query string | `/api/products?categoryId=...` | `/api/categories/{id}/products/cheap` | Filters combine freely; paths don't |
| Ids are opaque | `/api/products/0b7e5c...` (GUID) | `/api/products/17` | Sequential ids let anyone guess "18, 19, 20" and count your orders |

### 2.2 "But some things are actions, not things"

Real life isn't only CRUD. "Cancel this order" is an action. Two accepted options:

1. **Action sub-resource** (ShopLite uses this): `POST /api/orders/{id}/cancel`.
   It reads like a button on the order. POST because it changes state and isn't a plain replace.
2. **Model it as a state change**: `PATCH /api/admin/orders/{id}/status { "status": "Shipped" }`.
   Used for admin status moves (US-11) because the target state is the data.

Rule of thumb: if the client says *what the new state should be*, use PUT/PATCH; if it asks the
server to *perform a business action with rules*, a `POST .../action` is clearer.

### 2.3 ShopLite's routes, read as sentences

| Route | Reads as |
|---|---|
| `GET /api/products?search=mouse&page=2` | "Products matching 'mouse', page 2" |
| `GET /api/products/{id}` | "That product" |
| `GET /api/categories` | "All categories" |
| `POST /api/orders` | "Create an order in the orders collection" |
| `GET /api/orders` | "My orders" (the server decides "my" from the current user, never from a query param) |
| `POST /api/orders/{id}/cancel` | "Cancel that order" |

Note the last-but-one: **"my orders" is not `/api/orders?customerId=...`**. If the client could pass
the customer id, any user could read anyone's orders by changing the URL. Identity comes from
`ICurrentUser` (Week 3: the JWT), never from input.

---

## 3. HTTP methods: safe and idempotent

Two words you'll be asked about in interviews:

- **Safe**: doesn't change anything on the server. Like *reading the menu*.
- **Idempotent**: doing it once or ten times leaves the server in the same state. Like *pressing a
  lift button*: pressing it five times still calls one lift. Ordering a coffee is **not** idempotent:
  order five times, get five coffees.

| Method | Safe | Idempotent | Typical response | ShopLite example |
|---|---|---|---|---|
| GET | ✅ | ✅ | 200 | Product list, product detail |
| POST | ❌ | ❌ | 201 + `Location` | Create product, place order |
| PUT | ❌ | ✅ | 200 (or 204) | Replace product details |
| PATCH | ❌ | ⚠ not guaranteed | 200 | Change order status |
| DELETE | ❌ | ✅ | 204 | Soft-delete a product |

**Why this matters for real:** networks fail. If a request times out, did it happen or not?
- For GET/PUT/DELETE, the client (or a proxy, or Week 4's resilience handler) can **safely retry**.
- For POST "place order", a blind retry could create **two orders and take stock twice**. That's why
  TRD §7.6 says reservations aren't blindly retried, and why the reservation carries an
  `orderReference`: a so-called **idempotency key**, so the server can say "I've already done this one".
  Stripe, Razorpay and most payment APIs work exactly this way.

---

## 4. Status codes: the API's facial expressions

The first digit tells you who's responsible:

| Family | Meaning | Real-world equivalent |
|---|---|---|
| 2xx | It worked | "Here's your coffee" |
| 3xx | Look elsewhere | "We moved to the shop next door" |
| 4xx | **Your** request has a problem | "We don't have that size", "You need to show ID" |
| 5xx | **Our** server has a problem | "The coffee machine broke" |

Why it matters: monitoring dashboards alert on 5xx (our bug) but not 4xx (client mistakes).
Returning 500 for "product not found" would page someone at 3 AM for nothing; returning 200 with
`{ "error": "..." }` hides failures from every tool.

### 4.1 The ones ShopLite uses

| Code | When | ShopLite example |
|---|---|---|
| **200 OK** | Read or update succeeded | `GET /api/products/{id}` |
| **201 Created** | New resource created. Add a `Location` header with its URL | `POST /api/products` → `Location: /api/products/0b7e...` |
| **204 No Content** | Done, nothing to send back | `DELETE /api/products/{id}` |
| **400 Bad Request** | Input is malformed or invalid | `price: -5`, `pageSize: 500`, `minPrice > maxPrice` |
| **401 Unauthorized** | *Who are you?* No/invalid token (the name is misleading: it means **unauthenticated**) | Week 3: calling `/api/orders` without signing in |
| **403 Forbidden** | *I know who you are, and you can't do this* | Week 3: shopper calls `POST /api/products` |
| **404 Not Found** | No such resource **or not yours** | Unknown product id; another shopper's order id |
| **409 Conflict** | Request is valid, but clashes with current state | Duplicate SKU, not enough stock, cancelling a shipped order, someone else edited the product |
| **500 Internal Server Error** | Unexpected bug | An exception we didn't plan for |
| **503 Service Unavailable** | A dependency is down; try later | Week 4: Catalog is down when Orders calls it |

### 4.2 Tricky decisions, explained

- **400 vs 409.** 400 = "this request could never succeed as written" (negative price). 409 = "this
  request is fine, but not *right now*" (stock ran out; the same request may succeed after a restock).
- **Why 404 (not 403) for someone else's order?** A 403 confirms the order *exists*. An attacker
  could probe ids and learn how many orders you have. 404 reveals nothing. GitHub does the same for
  private repos you can't access.
- **400 vs 422.** Some APIs use 422 for validation errors. ASP.NET Core's built-in
  `ValidationProblem` uses **400**, so ShopLite does too. Consistency beats theory.
- **Empty search result** is **200 with `items: []`**, not 404. The *collection* exists; it's just empty.

---

## 5. ProblemDetails: one shape for every error

Imagine every department in a company reporting problems on a different scrap of paper. Now
imagine one standard form with the same boxes. That's **ProblemDetails** (RFC 9457, which replaced
RFC 7807): a standard JSON shape for errors.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Insufficient stock",
  "status": 409,
  "detail": "Not enough stock for 1 product.",
  "instance": "/api/orders",
  "code": "insufficient_stock",
  "shortages": [ { "productId": "91aa...", "requested": 1, "available": 0 } ],
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

| Field | Meaning |
|---|---|
| `type` | A URL identifying the *kind* of problem |
| `title` | Short human summary, same for every occurrence of this kind |
| `status` | The HTTP status, repeated in the body (handy in logs) |
| `detail` | This specific occurrence, in words |
| `instance` | Which request it was about |
| **extensions** | Anything extra: ShopLite adds `traceId` everywhere, plus `code` and data like `shortages` |

Validation errors use the subtype **ValidationProblemDetails**, which adds an `errors` map, so the
UI can show each message under its own field (Week 2, T2.17):

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "sku":   ["SKU must be 3-32 characters: letters, digits and dashes."],
    "price": ["Price must be greater than 0."]
  },
  "traceId": "..."
}
```

**Why `traceId` matters:** a user screenshots an error; you search the logs (Week 4: the Aspire
dashboard) for that traceId and see the exact request, its SQL and the exception. That's how real
support teams debug.

### 5.1 How ShopLite produces ProblemDetails (already in `Program.cs`)

| Piece | What it does |
|---|---|
| `AddProblemDetails(...)` | Registers the ProblemDetails writer; our callback adds `traceId` to *every* problem |
| `UseExceptionHandler()` + `ShopLiteExceptionHandler` | Unhandled exceptions → 500 ProblemDetails (no stack trace leaked) |
| `UseStatusCodePages()` | An endpoint that returns a bare `404`/`405` with no body gets a ProblemDetails body |
| `TypedResults.ValidationProblem(errors)` | 400 with the `errors` map |
| `TypedResults.Problem(detail, statusCode: 409, extensions: ...)` | Any other problem, with custom fields |

---

## 6. Validation: check at the door *and* inside

Think of an airport: the **check-in desk** validates your bag size and ticket (friendly, tells you
everything wrong at once). **Security** is the last line: if something dangerous got through
check-in, it still stops it.

| Layer | ShopLite | Returns |
|---|---|---|
| **Edge** (check-in) | FluentValidation validator on the request DTO (T1.19) | 400 with **all** field errors at once |
| **Domain** (security) | `Product` constructor throws on bad price/stock/SKU (done ✅) | Should never fire if the edge did its job; mapped to 400 by the exception handler as a safety net |
| **Database** (the last wall) | Check constraints `price > 0`, `stock_quantity >= 0`, unique SKU | DB error → mapped to 409/500 |

Why all three? The edge gives *good UX*, the domain guarantees *no invalid object ever exists*, and
the database protects against bugs and concurrent requests (two admins creating the same SKU at the
same millisecond both pass the edge check: only the unique index catches the second one).

**Return all errors at once.** A form that reports one error per submit is the "Please fix your
password. OK. Now please fix your email. OK. Now..." experience everyone hates.

---

## 7. Paging, filtering and sorting

### 7.1 Why page at all
The catalog might have 50 products today and 50,000 later. Sending everything would be like a
waiter bringing every dish on the menu to the table. Paging = bring 20, and a way to ask for more.

### 7.2 Offset paging (ShopLite) vs keyset paging

**Offset paging:** `?page=3&pageSize=20` → SQL `ORDER BY name LIMIT 20 OFFSET 40`.
Simple, lets the UI jump to "page 7", and shows "page 3 of 7". Used by Amazon search, admin grids.

- Weakness 1: the database still *walks past* the first 40 rows; page 5,000 is slow.
- Weakness 2: if a product is added while you browse, items shift: you may see one twice or miss one.

**Keyset (cursor) paging:** `?after=<last name seen>&limit=20` → `WHERE name > 'Keyboard' ORDER BY name LIMIT 20`.
Fast at any depth and stable while data changes. Used by infinite-scroll feeds (Twitter/X, Instagram,
the GitHub API). But you can't jump to "page 7".

ShopLite uses **offset** because it's a catalog with a numbered pager and small data. Knowing when
you'd switch to keyset is a good interview answer.

### 7.3 The rules ShopLite follows

1. **Always sort before paging**, and add a **tie-breaker**. Sorting by price alone: two products at
   ₹499 can swap places between requests, so one appears on both page 1 and page 2. Sort by
   `price, id` instead. (Small detail, real bug.)
2. **Cap the page size** (`MaxPageSize = 50`, from `CatalogOptions`). Otherwise someone sends
   `pageSize=1000000` and your DB has a bad day. Over the cap → 400, not a silent clamp, so the
   client learns the rule.
3. **Return the totals** so the UI can draw a pager:
   ```json
   { "items": [ ... ], "page": 2, "pageSize": 20, "totalCount": 137, "totalPages": 7 }
   ```
   That's `PagedResult<T>`, already in `Common/`.
4. **Filters are optional and combinable**: `?search=mouse&categoryId=...&minPrice=500&maxPrice=2000&sort=-price`.
5. **Sort syntax**: field name ascending, `-` prefix for descending (`price`, `-price`, `newest`).
   A whitelist (`switch`) maps these to columns. Never build `ORDER BY` from raw user text: that's
   an SQL-injection door.

---

## 8. Building it with minimal APIs (today's T1.15)

### 8.1 Route groups
```csharp
var products = app.MapGroup("/api/products").WithTags("Products");
products.MapGet("/{id:guid}", GetProductByIdAsync).WithName("GetProductById");
```
- `MapGroup` = shared prefix + shared settings (tags now, `.RequireAuthorization()` in Week 3).
- `{id:guid}` is a **route constraint**: `/api/products/abc` doesn't match the route at all → 404,
  and your handler never sees a non-GUID.

### 8.2 `TypedResults` and `Results<...>`: honest return types
```csharp
static async Task<Results<Ok<ProductDto>, NotFound>> GetProductByIdAsync(
    Guid id, CatalogDbContext db, CancellationToken ct)
{
    var product = await db.Products.AsNoTracking()
        .Where(p => p.Id == id)
        .Select(p => new ProductDto(/* ... */))
        .FirstOrDefaultAsync(ct);

    return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
}
```
- The return type **declares every possible outcome**: 200 with `ProductDto`, or 404.
- Swagger reads this signature and documents both responses automatically, with no extra attributes.
- The compiler stops you returning an outcome you didn't declare.
- The bare `NotFound()` gets a ProblemDetails body from `UseStatusCodePages()`.

`Results.Ok(...)` (untyped) also works but returns `IResult`, so Swagger can't see what's inside.
**Prefer `TypedResults`.**

### 8.3 Binding query parameters neatly with `[AsParameters]`
```csharp
public sealed record ProductQuery(
    string? Search, Guid? CategoryId, decimal? MinPrice, decimal? MaxPrice,
    string? Sort, int? Page, int? PageSize);

products.MapGet("/", ([AsParameters] ProductQuery query, ProductService svc, CancellationToken ct)
    => svc.SearchAsync(query, ct));
```
Seven query-string values become one object: easy to validate and pass to a service (tomorrow's T1.18).

### 8.4 Small conventions that save pain later
- **JSON is camelCase** (ASP.NET Core default): `stockQuantity`, not `StockQuantity`.
- **Enums as strings**: `"stockStatus": "LowStock"` reads better than `1`, and adding a new enum value
  doesn't silently change the meaning of numbers:
  ```csharp
  builder.Services.ConfigureHttpJsonOptions(o =>
      o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
  ```
- **Times in UTC, ISO-8601**: `"createdAt": "2026-12-22T08:30:00+00:00"`. The UI converts to IST for display.
- **Money as a number with 2 decimals** in JSON; `decimal` in C#, never `double`.
- **Never return EF entities.** Always map to DTO records: entities leak columns (e.g. `IsActive`),
  can cause JSON cycles (Product → Category → Products → ...), and tie your public contract to your tables.

---

## 9. OpenAPI: the menu card of your API

A restaurant menu lists every dish, its ingredients and price, so you can order without visiting
the kitchen. **OpenAPI** is that menu for an API: a JSON document (`/swagger/v1/swagger.json`) that
lists every endpoint, parameter, request body, response and status code.

What reads the menu:
- **Swagger UI** (`/swagger`): a clickable page to try endpoints. Your Week 1 demo tool.
- **Week 2's code generator** (`@rtk-query/codegen-openapi`) turns it into typed React hooks like
  `useGetApiProductsQuery`. If the OpenAPI document is wrong, the generated frontend code is wrong:
  **accurate return types today = less frontend work next week**.
- Other teams, Postman imports, contract tests.

How it's produced on .NET 8: **Swashbuckle** walks the endpoint metadata (`TypedResults`,
`.WithName`, `.WithTags`, `.Produces<T>()`, XML comments) and writes the document.
(.NET 9+ has built-in `AddOpenApi()`; on .NET 8 Swashbuckle is the standard. Worth knowing for interviews.)

Make the menu good:
```csharp
products.MapGet("/{id:guid}", GetProductByIdAsync)
    .WithName("GetProductById")                 // stable operationId → nice generated hook names
    .WithSummary("Get one product by id")       // shown in Swagger UI
    .WithDescription("Returns 404 for unknown or inactive products.");
```

---

## 10. Things you can skip (but should be able to name)

| Topic | One-line answer if asked |
|---|---|
| **Versioning** | `/api/v1/...` or a header; add when you have external clients you can't update together. ShopLite's client ships with the API, so not needed |
| **HATEOAS** | Responses include links to next actions; rarely used in practice. Skipped by the plan |
| **OData** | A query language over REST (`$filter`, `$expand`); powerful but heavy. Skipped |
| **gRPC** | Binary, contract-first RPC over HTTP/2; great service-to-service, not for browsers directly. Skipped |
| **ETags / `If-Match`** | HTTP's own optimistic-concurrency mechanism; ShopLite uses EF's row version instead (T1.20) |

---

## 11. Self-check

1. Rewrite `POST /api/createNewProduct` and `GET /api/product/getById?id=5` RESTfully.
2. Why is `GET /api/orders?customerId=abc` a security bug in ShopLite?
3. Which methods are idempotent? Why does that matter when a request times out?
4. A shopper orders the last keyboard, but stock just hit 0. Status code? And for `price: -10`?
5. Why return 404 instead of 403 when shopper A asks for shopper B's order?
6. What's the difference between `title` and `detail` in ProblemDetails? Why add `traceId`?
7. Why sort by `price, id` instead of just `price` before paging?
8. Offset vs keyset paging: one advantage of each.
9. `Results<Ok<ProductDto>, NotFound>` vs `IResult`: what do you gain?
10. Why must the OpenAPI document be accurate *this* week, specifically for ShopLite?

<details><summary>Answers</summary>

1. `POST /api/products` and `GET /api/products/{id}`.
2. Any user can read another user's orders by changing the parameter. "My" must come from the authenticated user.
3. GET, PUT, DELETE (and HEAD/OPTIONS). Idempotent calls can be retried safely after a timeout; a retried POST may create duplicates.
4. 409 Conflict (valid request, current state prevents it). 400 Bad Request.
5. 403 confirms the order exists; 404 leaks nothing, so ids can't be probed.
6. `title` = the kind of problem (same every time); `detail` = this occurrence. `traceId` links the error a user sees to the exact logs/trace.
7. Rows with equal prices can come back in different orders between requests, causing duplicates/missing items across pages; `id` makes the order unique and stable.
8. Offset: jump to any page, show "page X of Y". Keyset: fast at any depth, stable when data changes.
9. Compile-time checked outcomes and automatic, accurate OpenAPI responses.
10. Week 2 generates the React API client from it; mistakes become frontend bugs.
</details>

## Resources (from the plan)
- OpenAPI in ASP.NET Core (Swashbuckle): https://learn.microsoft.com/aspnet/core/tutorials/getting-started-with-swashbuckle
- Microsoft REST API guidelines: https://github.com/microsoft/api-guidelines
- Minimal API responses (TypedResults): https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/responses
- RFC 9457 Problem Details: https://www.rfc-editor.org/rfc/rfc9457
