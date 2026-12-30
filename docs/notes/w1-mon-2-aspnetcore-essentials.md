# Week 1 · Mon · T1.02: ASP.NET Core essentials

> Time box: **1.5 hours**. Focus: DI lifetimes, middleware pipeline, options pattern, logging,
> environment config. Skip for now: Razor Pages, Blazor, gRPC.
> Everything here goes straight into ShopLite's `Program.cs` this afternoon (T1.05).

---

## 0. The big picture: what happens to one request

```
Program.cs
 ├─ builder = WebApplication.CreateBuilder(args)   ← reads configuration, sets up logging, creates DI container builder
 ├─ builder.Services.Add...()                       ← REGISTER services (DI)
 ├─ app = builder.Build()                           ← container is built; no more registrations
 ├─ app.Use...()                                    ← build the MIDDLEWARE pipeline (order matters!)
 ├─ app.Map...()                                    ← register ENDPOINTS
 └─ app.Run()                                       ← start Kestrel

HTTP request → Kestrel → middleware 1 → middleware 2 → ... → endpoint (your handler) → back out through the same middleware in reverse → response
```

Two phases to keep apart in your head:
- **Before `Build()`**: configure *what exists* (services, options, config sources).
- **After `Build()`**: configure *how a request flows* (middleware, endpoints).

---

## 1. Dependency injection (DI)

ASP.NET Core has a built-in container (`IServiceCollection` → `IServiceProvider`). You register a
service type and how long instances live; the framework constructs objects and passes in their
dependencies.

```csharp
builder.Services.AddSingleton<IClock, SystemClock>();          // one instance for the whole app
builder.Services.AddScoped<ProductService>();                  // one instance per HTTP request
builder.Services.AddTransient<IOrderNumberGenerator, OrderNumberGenerator>(); // new instance every time it's requested
builder.Services.AddDbContext<CatalogDbContext>(o => o.UseNpgsql(cs));  // DbContext is SCOPED by default
```

### 1.1 Lifetimes: which one to choose

| Lifetime | Lives for | Use for | ShopLite examples |
|---|---|---|---|
| **Singleton** | App lifetime | Stateless + thread-safe, or expensive shared state | `IClock`, Redis `IConnectionMultiplexer`, `IHttpClientFactory` |
| **Scoped** | One HTTP request | Anything holding per-request state or a DbContext | `CatalogDbContext`, `ProductService`, `OrderService`, `ICurrentUser` |
| **Transient** | Each resolution | Lightweight, stateless, cheap to create | Validators, small helpers |

A simple rule: **if it touches a DbContext or the current user, it's scoped.**

### 1.2 Captive dependency: the classic interview bug

A longer-lived service must not depend on a shorter-lived one.

```csharp
builder.Services.AddSingleton<PriceCache>();         // lives forever
public class PriceCache(CatalogDbContext db) { }     // ❌ DbContext is scoped
```

The singleton is created once and **captures** the first request's DbContext forever: it gets
disposed after that request, isn't thread-safe, and holds stale tracked entities.

- In the **Development** environment, ASP.NET Core turns on **scope validation**, so this throws
  `InvalidOperationException: Cannot consume scoped service ... from singleton ...` at startup or first use. (Another reason to run locally in Development.)
- Fix: make the consumer scoped, **or** inject `IServiceScopeFactory` and create a scope when needed (used in background services):

```csharp
public sealed class SeedDataHostedService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await SeedData.EnsureSeededAsync(db, ct);
    }
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
```

| Consumer ↓ / Dependency → | Singleton | Scoped | Transient |
|---|---|---|---|
| Singleton | ✅ | ❌ captive | ⚠ becomes effectively singleton |
| Scoped | ✅ | ✅ | ✅ |
| Transient | ✅ | ✅ (inside a request) | ✅ |

### 1.3 Ways to get a service

```csharp
// 1. Constructor injection (preferred): classes, primary constructors
public sealed class OrderService(OrdersDbContext db, ICatalogClient catalog, ICurrentUser user) { }

// 2. Minimal API handler parameters: resolved per request automatically
app.MapGet("/api/products/{id:guid}", async (Guid id, ProductService svc, CancellationToken ct) => ...);

// 3. Service locator: avoid in app code (hides dependencies, hard to test)
var svc = httpContext.RequestServices.GetRequiredService<ProductService>();
```

### 1.4 Useful registration tricks

```csharp
// Swap implementation by config / week: Week 1 in-process, Week 3 over HTTP (ADR-001)
builder.Services.AddScoped<ICatalogClient, InProcessCatalogClient>();
// builder.Services.AddHttpClient<ICatalogClient, HttpCatalogClient>(c => c.BaseAddress = new("https+http://catalog"));

// TryAdd: register only if nobody registered it yet (library-friendly)
builder.Services.TryAddSingleton<IClock, SystemClock>();

// Keyed services (.NET 8): several implementations of one interface
builder.Services.AddKeyedSingleton<IPaymentGateway, FakeGateway>("fake");
public class Checkout([FromKeyedServices("fake")] IPaymentGateway gateway) { }

// HttpClient: never `new HttpClient()` per call (socket exhaustion); use IHttpClientFactory / typed clients
builder.Services.AddHttpClient<HttpCatalogClient>();
```

**Why DI matters for tests:** `OrderService` depends on `ICatalogClient`, so the unit test
(T1.25) passes an NSubstitute fake that returns "insufficient stock" without any database.

---

## 2. Middleware pipeline

Middleware are components chained together. Each one can act **before** calling `next`, **after**
it returns, or **short-circuit** (not call `next`).

```csharp
app.Use(async (context, next) =>
{
    var sw = Stopwatch.StartNew();          // BEFORE: on the way in
    await next(context);                    // pass to the next middleware / endpoint
    sw.Stop();                              // AFTER: on the way out
    context.RequestServices.GetRequiredService<ILogger<Program>>()
        .LogInformation("{Method} {Path} → {Status} in {Elapsed} ms",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, sw.ElapsedMilliseconds);
});
```

```
Request  ─► ExceptionHandler ─► HTTPS redirect ─► CORS ─► AuthN ─► AuthZ ─► Endpoint
Response ◄─ ExceptionHandler ◄─ HTTPS redirect ◄─ CORS ◄─ AuthN ◄─ AuthZ ◄─┘
```

### 2.1 Order matters: the recommended order

```csharp
var app = builder.Build();

app.UseExceptionHandler();        // 1. FIRST, so it catches exceptions from everything after it
app.UseStatusCodePages();         //    turns bare 404/405 into ProblemDetails bodies
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}
app.UseHttpsRedirection();        // 2.
// app.UseStaticFiles();          // 3. (not needed: UI is served by Vite/nginx)
// app.UseRouting();              //    implicit in minimal hosting; only needed if something must run between routing and endpoints
app.UseCors("ui");                // 4. before auth, so preflight OPTIONS requests are answered
app.UseAuthentication();          // 5. Week 3: who are you? (reads the JWT, sets HttpContext.User)
app.UseAuthorization();           // 6. Week 3: are you allowed? (needs User from step 5)

app.MapCatalogEndpoints();        // 7. endpoints
app.MapHealthChecks("/health");

app.Run();
```

Common mistakes and their symptoms:

| Mistake | Symptom |
|---|---|
| `UseAuthorization()` before `UseAuthentication()` | Every protected endpoint returns 401 even with a valid token |
| `UseExceptionHandler()` added last | Exceptions bypass it → raw 500s |
| `UseCors()` after auth | Browser preflight fails with CORS errors |

### 2.2 Writing reusable middleware

```csharp
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string Header = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context, ILogger<CorrelationIdMiddleware> logger)   // scoped deps go in InvokeAsync, not the ctor
    {
        var id = context.Request.Headers[Header].FirstOrDefault() ?? Guid.NewGuid().ToString("n");
        context.Response.Headers[Header] = id;
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await next(context);
        }
    }
}
app.UseMiddleware<CorrelationIdMiddleware>();
```

Note: middleware classes are created **once** (singleton-like). Inject scoped services as
`InvokeAsync` parameters, never through the constructor (captive dependency again).

`Use` vs `Run` vs `Map`: `Use` can call next; `Run` is terminal (never calls next); `Map`
branches the pipeline by path.

### 2.3 Middleware vs endpoint filters
- **Middleware**: runs for every request (logging, errors, CORS, auth).
- **Endpoint filters** (minimal APIs): run only for specific endpoints and see the bound arguments.
  ShopLite uses one for FluentValidation (T1.19):

```csharp
public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var arg = ctx.Arguments.OfType<T>().First();
        var result = await validator.ValidateAsync(arg, ctx.HttpContext.RequestAborted);
        return result.IsValid ? await next(ctx) : TypedResults.ValidationProblem(result.ToDictionary());
    }
}

products.MapPost("/", CreateProduct).AddEndpointFilter<ValidationFilter<CreateProductRequest>>();
```

---

## 3. Configuration and environments

### 3.1 Sources and precedence (later wins)

`WebApplication.CreateBuilder` loads, in this order:

1. `appsettings.json`
2. `appsettings.{Environment}.json` (e.g. `appsettings.Development.json`)
3. **User secrets** (only when Environment = Development)
4. **Environment variables**
5. **Command-line arguments**

So a value in an env var overrides `appsettings.json`: this is how Docker/Aspire inject settings
without changing files.

```json
// appsettings.json (committed: no secrets)
{
  "ConnectionStrings": { "CatalogDb": "Host=localhost;Port=5432;Database=shoplite;Username=shoplite" },
  "Catalog": { "DefaultPageSize": 20, "MaxPageSize": 50 },
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } }
}
```

```powershell
# user secrets (stored in %APPDATA%\Microsoft\UserSecrets, NOT in the repo)
dotnet user-secrets init --project src/ShopLite.Api
dotnet user-secrets set "ConnectionStrings:CatalogDb" "Host=localhost;Port=5432;Database=shoplite;Username=shoplite;Password=dev_only_pw" --project src/ShopLite.Api

# environment variable equivalent: ':' becomes '__' (double underscore)
$env:ConnectionStrings__CatalogDb = "Host=...;Password=..."
```

### 3.2 Environments
`ASPNETCORE_ENVIRONMENT` = `Development` / `Staging` / `Production` (default **Production** if unset!).
`launchSettings.json` sets it to Development for `dotnet run`. Use `app.Environment.IsDevelopment()`
to enable Swagger, seed data and the dev token endpoint only locally.

---

## 4. Options pattern

Bind a config section to a strongly typed class instead of reading strings everywhere.

```csharp
public sealed class CatalogOptions
{
    public const string Section = "Catalog";

    [Range(1, 100)] public int DefaultPageSize { get; init; } = 20;
    [Range(1, 100)] public int MaxPageSize { get; init; } = 50;
}

builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration(CatalogOptions.Section)
    .ValidateDataAnnotations()
    .Validate(o => o.DefaultPageSize <= o.MaxPageSize, "DefaultPageSize must be <= MaxPageSize")
    .ValidateOnStart();          // fail at startup, not on the first request that uses it
```

Consume it:

```csharp
public sealed class ProductService(CatalogDbContext db, IOptions<CatalogOptions> options)
{
    private readonly CatalogOptions _opts = options.Value;
}
```

### 4.1 `IOptions` vs `IOptionsSnapshot` vs `IOptionsMonitor`

| Interface | Lifetime | Picks up config changes? | Use when |
|---|---|---|---|
| `IOptions<T>` | Singleton | No (read once) | Default choice; settings that don't change at runtime |
| `IOptionsSnapshot<T>` | **Scoped** | Yes, re-read per request | Per-request fresh values; **cannot** be injected into singletons |
| `IOptionsMonitor<T>` | Singleton | Yes, `CurrentValue` + `OnChange` callback | Singletons that must react to changes (e.g. a cache TTL) |

Named options (several configs of the same type, e.g. two HTTP clients) use
`Configure<T>("name", ...)` and `IOptionsSnapshot<T>.Get("name")`.

**Why `ValidateOnStart`:** a typo in `appsettings` (e.g. `MaxPageSize: -1`) should stop the app
immediately in CI/compose, not cause a 500 for the first user hours later.

---

## 5. Logging

`ILogger<T>` is injected everywhere; the category is the class name, so you can filter per class.

```csharp
logger.LogInformation("Order {OrderNumber} placed with {LineCount} lines, total {Total}",
    order.OrderNumber, order.Items.Count, order.TotalAmount);
```

- **Structured logging:** use a **message template** with `{Placeholders}`, not string interpolation.
  `$"Order {order.OrderNumber} placed"` produces one flat string; the template keeps `OrderNumber` as
  a searchable field (in the Aspire dashboard / Seq / Elastic) and avoids formatting cost when the level is off.
- **Levels:** Trace < Debug < Information < Warning < Error < Critical. Configure per category in `Logging:LogLevel`.
- **Don't log secrets or personal data** (tokens, passwords, full request bodies).
- **Scopes** (`BeginScope`) attach fields like `CorrelationId` / `OrderNumber` to every log line inside them.

High-performance logging with the source generator (good for hot paths, and an interview talking point):

```csharp
public static partial class OrderLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Order {OrderNumber} placed with {LineCount} lines")]
    public static partial void OrderPlaced(ILogger logger, string orderNumber, int lineCount);
}

OrderLog.OrderPlaced(logger, order.OrderNumber, order.Items.Count);
```

Errors: log the exception object, not just its message: `logger.LogError(ex, "Failed to place order {OrderNumber}", number);`

---

## 6. Putting it together: ShopLite `Program.cs` (target for T1.05)

```csharp
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- configuration / options
builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration(CatalogOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// ---------- infrastructure
builder.Services.AddDbContext<CatalogDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("CatalogDb"))
     .UseSnakeCaseNamingConvention());
builder.Services.AddDbContext<OrdersDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("CatalogDb"))   // same DB, schema "orders" (Weeks 1–2)
     .UseSnakeCaseNamingConvention());

// ---------- application services
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICurrentUser, DemoCurrentUser>();        // Week 3: JwtCurrentUser
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<ICatalogClient, InProcessCatalogClient>(); // Week 3: HttpCatalogClient
builder.Services.AddScoped<OrderService>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// ---------- web concerns
builder.Services.AddProblemDetails(o =>
    o.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ShopLiteExceptionHandler>();   // maps concurrency → 409 etc.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddDbContextCheck<CatalogDbContext>();

var app = builder.Build();

// ---------- pipeline
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();

// ---------- endpoints
app.MapCatalogEndpoints();      // extension method in Catalog/Endpoints
app.MapHealthChecks("/health");

app.Run();

public partial class Program;   // lets WebApplicationFactory<Program> find it in Week 3 integration tests
```

Every line here is something you should be able to explain in the demo:
*why scoped, why ValidateOnStart, why the exception handler is first, why `partial class Program`.*

---

## 7. Self-check

1. `OrderService` is registered as singleton and takes `OrdersDbContext`. What goes wrong, and when do you find out?
2. Which lifetime is `AddDbContext` by default, and why?
3. Put in order: `UseAuthorization`, `UseExceptionHandler`, `UseAuthentication`, `UseCors`.
4. A middleware class needs `CatalogDbContext`. Where do you inject it?
5. The same setting is in `appsettings.json`, user secrets and an env var. Which value wins?
6. How do you write `ConnectionStrings:CatalogDb` as an environment variable?
7. A singleton cache service needs a TTL setting that can change without restart. Which options interface?
8. What's wrong with `logger.LogInformation($"Order {number} placed")`?
9. What is the default environment if `ASPNETCORE_ENVIRONMENT` is not set, and what does that mean for Swagger?
10. Middleware vs endpoint filter: which one would you use for request validation of one POST endpoint?

<details><summary>Answers</summary>

1. Captive dependency: the singleton holds one DbContext forever (disposed after the first request, not thread-safe). In Development, scope validation throws on resolution.
2. Scoped: one unit of work per request; DbContext isn't thread-safe and tracks entities per request.
3. `UseExceptionHandler` → `UseCors` → `UseAuthentication` → `UseAuthorization`.
4. As a parameter of `InvokeAsync`, not the constructor (middleware instances live for the app's lifetime).
5. The environment variable (later sources override earlier ones; command line would beat it).
6. `ConnectionStrings__CatalogDb`.
7. `IOptionsMonitor<T>` (singleton-safe, `CurrentValue` and `OnChange`).
8. Interpolation loses the structured `{OrderNumber}` field and formats the string even if the level is disabled.
9. `Production`, so the `IsDevelopment()` block doesn't run and Swagger is off.
10. An endpoint filter: it runs only for that endpoint and sees the bound request object.
</details>

## Resources (from the plan)
- Dependency injection: https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection
- Middleware: https://learn.microsoft.com/aspnet/core/fundamentals/middleware/
- Options pattern: https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options
