# Week 1 · Thu · T1.23–T1.25: FastEndpoints, OrderService, unit tests with NSubstitute

> Time box: **30 minutes** reading, then review the code. PR due **12 PM**.
> Focus: FastEndpoints vs minimal APIs; orchestrating a use case; unit tests with fakes.
> Skip for now: FastEndpoints plugins, job queues.

---

## 1. FastEndpoints in one picture: REPR

**REPR** = **R**equest, **E**ndpoint, **R**esponse. One folder per use case, one class per role:

```
Orders/Endpoints/PlaceOrder/
  PlaceOrderRequest.cs        what comes in   (JSON body)
  PlaceOrderLineRequest.cs    one line of it
  PlaceOrderValidator.cs      rules for what comes in
  PlaceOrderEndpoint.cs       route + handler: calls OrderService, maps result → HTTP
```

Real-world picture: a bank with **one counter per service** (deposits, loans, passports), each with
its own form and its own clerk, instead of one big counter handling everything. Adding a new
service means adding a new counter, without touching the others.

```csharp
public sealed class PlaceOrderEndpoint(OrderService orderService)
    : Endpoint<PlaceOrderRequest, Results<Created<OrderDto>, ProblemHttpResult>>
{
    public override void Configure()
    {
        Post("/orders");          // + RoutePrefix "api" → POST /api/orders
        AllowAnonymous();         // FastEndpoints requires auth BY DEFAULT; Week 3 replaces this
        Tags("Orders");
    }

    public override async Task<Results<Created<OrderDto>, ProblemHttpResult>> ExecuteAsync(
        PlaceOrderRequest req, CancellationToken ct) { ... }
}
```

Things to notice:
- **Constructor injection** (primary constructor). An endpoint instance is created per request, so
  scoped services such as `OrderService` are fine.
- **Secure by default:** forget `AllowAnonymous()` and you get 401. Minimal APIs are the opposite
  (open unless you add `RequireAuthorization()`). Good interview point.
- **Validators are discovered automatically:** any `Validator<PlaceOrderRequest>` class runs before
  `ExecuteAsync`; no filter to attach.
- **Union return types** (`Results<...>`) work exactly like in minimal APIs.

---

## 2. Minimal APIs vs FastEndpoints (ADR-003): what you'll say in the demo

| | Minimal APIs (Catalog) | FastEndpoints (Orders) |
|---|---|---|
| Shape | Static methods mapped in a route group | One class per endpoint (REPR) |
| Dependencies | Built in, nothing to install | NuGet package |
| Validation | You wire it (our `ValidationFilter<T>`) | Built in, auto-discovered `Validator<T>` |
| Auth default | Open | **Closed** (must `AllowAnonymous()` or set policies) |
| Request binding | Parameters (route, query, body, DI) | One request DTO, filled from route + query + body |
| Swagger | Swashbuckle or NSwag | NSwag via `FastEndpoints.Swagger` (also documents minimal APIs) |
| Grows well to | A handful of simple CRUD endpoints | Dozens of endpoints with their own rules |
| Testability | Static handler methods | Endpoint classes; logic in services either way |

**Verdict for ShopLite:** both are fine; the real logic sits in services/entities either way.
Minimal APIs for a small CRUD surface; FastEndpoints when a module has many endpoints that each
need validation, summaries and (Week 3) auth policies.

**Swagger change today:** Swashbuckle can't see FastEndpoints. `FastEndpoints.Swagger` (built on
NSwag) documents **both** kinds, so we switched. Same URL: `/swagger`, JSON at `/swagger/v1/swagger.json`.

**Validation errors stay consistent:** FastEndpoints' default error JSON differs from ASP.NET's.
We configure its `ResponseBuilder` to return the same `{ title, status, errors: { field: [...] } }`
shape as Catalog, so the Week 2 UI handles one format.

---

## 3. `OrderService`: orchestrating a use case

An endpoint should say *what* happened in HTTP terms; a **service** decides *what to do*.
Placing an order touches two modules, so it's a small **orchestration**:

```
PlaceOrderAsync(lines)
 1. merge duplicate products              {kb,1}+{kb,1} → {kb,2}
 2. catalog.ReserveStockAsync(lines)      all-or-nothing, returns current names + PRICES
      ├─ ProductsNotFound   → return result (endpoint: 404)
      └─ InsufficientStock  → return result (endpoint: 409 with shortages)
 3. build OrderItems from the RESERVATION (never from the request: the client sends no prices)
 4. new Order(number, currentUser.Id, items, now)     → status Pending, total calculated
 5. SaveChangesAsync
      └─ fails? → catalog.ReleaseStockAsync(lines)   ← COMPENSATION, then rethrow (500)
 6. return Placed(orderDto)               (endpoint: 201 Created + Location)
```

### 3.1 Compensation: the "undo" step
Stock (Catalog) and the order (Orders) are saved in **two separate transactions**: in Week 3 they're
two databases, and one transaction can't span both. So if step 5 fails after step 2 succeeded,
we **compensate**: put the stock back. Like a hotel that took a room off the market for your
booking: if the payment step crashes, it must release the room.

**Known gap (ADR-004):** if the process crashes *between* 2 and 5, nothing compensates. The
production answer is the **outbox pattern / saga** (write "intent" records and retry). Out of scope
for 4 weeks, but say it in the demo: it shows you see the gap.

### 3.2 Expected outcomes are results, not exceptions
"Not enough stock" is a normal day in a shop, not an error. So `OrderService` returns a
`PlaceOrderResult` with a status (`Placed`, `ProductsNotFound`, `InsufficientStock`) and the endpoint
`switch`es on it. Exceptions are kept for the unexpected (DB down → 500).

### 3.3 Cancel: same race, same cure
Two cancel clicks at once: both read "Pending", both cancel, **both release stock** → stock goes up
twice. Fix (same idea as Wednesday's stock UPDATE): change status with an atomic conditional update:

```sql
UPDATE orders.orders SET status = 'Cancelled', updated_at = @now
WHERE id = @id AND customer_id = @me AND status = 'Pending';    -- 1 row = we won, 0 rows = someone else did
```
Only the request that updated 1 row releases the stock.

### 3.4 "My orders" means mine
Every query filters `CustomerId == currentUser.Id`. Asking for someone else's order id returns
**404**, not 403 (Tuesday's REST note: don't confirm it exists).

### 3.5 Order numbers
`SL-20261224-7F3A9C`: prefix, UTC date, 6 random hex characters (`RandomNumberGenerator`). Readable on a
phone call, not guessable, and the unique index catches the (astronomically rare) collision.
Behind `IOrderNumberGenerator` so tests can use a fixed number.

---

## 4. Unit testing `OrderService` with fakes

A **unit test** checks one piece of logic in isolation, fast (milliseconds), with no network.
`OrderService` depends on things we don't want in a unit test (Catalog, the clock, the user), so we
pass **test doubles**:

| Dependency | In the test | Why |
|---|---|---|
| `ICatalogClient` | NSubstitute fake: "return InsufficientStock" | Test each outcome without a real catalog |
| `ICurrentUser` | Fake returning `"shopper-1"` | Check orders are saved for the caller |
| `IOrderNumberGenerator` | Fake returning `"SL-TEST-000001"` | Deterministic assertions |
| `TimeProvider` | Fake returning a fixed time | No flaky "now" |
| `OrdersDbContext` | EF Core **InMemory** provider | Saves/reads without PostgreSQL |

```csharp
var catalog = Substitute.For<ICatalogClient>();
catalog.ReserveStockAsync(Arg.Any<IReadOnlyCollection<StockLine>>(), Arg.Any<CancellationToken>())
       .Returns(StockReservationResult.Insufficient([new StockShortage(productId, 2, 0)]));

var result = await service.PlaceOrderAsync([new StockLine(productId, 2)], CancellationToken.None);

Assert.AreEqual(PlaceOrderStatus.InsufficientStock, result.Status);
Assert.AreEqual(0, await db.Orders.CountAsync());          // nothing saved
```

**Arrange, Act, Assert** (AAA): set up fakes → call the method once → check the outcome.
Test names say *method_condition_expectedResult*: `PlaceOrder_WhenStockInsufficient_ReturnsConflict`.

### 4.1 The honest limits of InMemory (interview favourite)
The InMemory provider is **not a real database**: no SQL, no constraints, no transactions, no
`ExecuteUpdate`. Fine for "did the service save the right order?"; useless for "is the stock
UPDATE race-free?". That's why:
- **Unit tests** (today): service logic with InMemory + fakes.
- **Integration tests** (Week 3): real PostgreSQL in Docker via **Testcontainers** + `WebApplicationFactory`,
  including "two orders for the last item → one 201, one 409".

---

## 5. Getting the PR and demo right (T1.26–T1.30)

- PR description: `docs/pr-week-1.md` (copy into GitHub): what, why, how to run, screenshots,
  AI-assisted parts (from `docs/ai-assisted.md`), checklist.
- Demo script: `docs/demo-week-1.md`, 10 minutes, from a clean clone. **Rehearse once with a timer.**
- Ground rule 4: **running app, no slides**.

---

## 6. Self-check

1. What does REPR stand for, and what goes in each file of `PlaceOrder/`?
2. What happens if you remove `AllowAnonymous()` from a FastEndpoints endpoint today?
3. Why did we switch from Swashbuckle to `FastEndpoints.Swagger`?
4. Where does an order line's unit price come from, and why not from the request?
5. Explain compensation in one sentence, and the gap it leaves.
6. Why is "insufficient stock" a result value and not an exception?
7. How does cancel avoid releasing stock twice?
8. What can't the EF InMemory provider test, and where do we test that instead?

<details><summary>Answers</summary>

1. Request, Endpoint, Response: the request DTO, its validator, and the endpoint class (route + handler); the response is the DTO it returns.
2. Every call returns 401: FastEndpoints endpoints require authorization unless told otherwise.
3. Swashbuckle can't see FastEndpoints endpoints; FastEndpoints.Swagger (NSwag) documents both FastEndpoints and minimal APIs.
4. From Catalog's reservation result (the current price); the client could send any price, so it's never trusted.
5. If saving the order fails after stock was reserved, we release the stock; a crash between the two steps still leaks the reservation (fix: outbox/saga).
6. It's an expected business outcome the caller must handle (→ 409); exceptions are for unexpected failures.
7. An atomic conditional UPDATE (`... AND status = 'Pending'`): only the request that changed 1 row releases stock.
8. SQL behaviour: constraints, transactions, `ExecuteUpdate`, concurrency. Week 3 integration tests on real PostgreSQL (Testcontainers).
</details>

## Resources (from the plan)
- FastEndpoints: https://fast-endpoints.com/docs/get-started
- Minimal APIs overview: https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/overview
- MSTest: https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-mstest
- NSubstitute: https://nsubstitute.github.io/help/getting-started/
