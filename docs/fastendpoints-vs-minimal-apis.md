# Choosing an API framework: minimal APIs, FastEndpoints, controllers and others (ADR-003)

## Short answer

| Situation | Use | Why |
|---|---|---|
| Default for a new HTTP API; small service; few endpoints | **Minimal APIs** | Built in, no extra dependency, and Microsoft's recommended starting point |
| Many endpoints, each with its own validation, policies and docs | **FastEndpoints** | One class per endpoint; validation is found and run automatically |
| Existing MVC codebase, or you need OData or custom model binders | **Controllers (MVC)** | Those features are native only there |
| Service-to-service calls, streaming, strict contracts | **gRPC** | Binary protocol and generated clients; browsers need gRPC-Web |
| Many different clients that each want different fields | **GraphQL (Hot Chocolate)** | The client chooses the fields; costs more in caching and query limits |

**ShopLite uses two on purpose.** The training plan asks for the comparison. In a real product I would
pick one per service, because two styles means two sets of conventions to learn and maintain.

- **Catalog → minimal APIs:** four simple endpoints, mostly one query each.
- **Orders → FastEndpoints:** each action has its own request, validator and outcomes (404, 409),
  and Week 3 adds a policy per endpoint.

If I had to keep only one for ShopLite, I would keep **minimal APIs**: about eight endpoints don't
justify a third-party dependency. I would reconsider at roughly 20+ endpoints (my judgement, not a rule).

## Detailed comparison

| | Minimal APIs | FastEndpoints | Controllers (MVC) |
|---|---|---|---|
| Comes from | ASP.NET Core | NuGet package (MIT, community) | ASP.NET Core |
| Code shape | Handler methods + `MapGroup` | One class per endpoint (REPR: Request-Endpoint-Response) | One class per resource, many actions |
| Main risk as it grows | Large mapping files unless you organise them yourself | Dependency on a third party's releases | Large controllers with many injected services |
| Validation | We wrote `ValidationFilter<T>` and attach it per endpoint | `Validator<T>` found and run automatically | Data annotations run automatically with `[ApiController]` |
| Default access | Open | **Closed** until `AllowAnonymous()` or a policy | Open |
| Input binding | Method parameters | One request DTO | Parameters + attributes; custom binders |
| Reusable logic | Endpoint filters | Pre/post processors | Action filters |
| Unit testing | Call the static method | Create the endpoint with its factory helper | Create the controller |

In all three, business rules belong in services and entities, so switching later mostly changes the outer layer.

## Performance

Figures published by **FastEndpoints itself**, so treat them as indicative
([source](https://fast-endpoints.com/benchmarks)):

| | Mean per request | Memory per request | Load test (.NET 10) |
|---|---|---|---|
| Minimal APIs | 19.84 μs | 15.12 KB | 211,332 req/s |
| FastEndpoints | 22.95 μs | 15.25 KB | 204,181 req/s |
| Controllers | 36.78 μs | 22.52 KB | 144,647 req/s |

The gap is about 0.02 ms. Our product list takes 3 to 100+ ms, almost all of it in the database
([measurements](review-week-1.md#3-why-only-51-products)). **So speed is not a reason to choose between
them here; code organisation is.**

## Other options, and why not here

| Option | What it is | Why not in ShopLite |
|---|---|---|
| Carter | Thin library that groups minimal API routes into modules | `MapGroup` + extension methods already do this |
| gRPC | Contract-first RPC over HTTP/2 | The browser is our client. Possible for Orders → Catalog in Week 3, but the plan uses HTTP |
| GraphQL (Hot Chocolate) | Query language for APIs | One UI with fixed screens doesn't need it |
| OData | Standard query options (`$filter`, `$orderby`) | Exposes more query power than our whitelisted sort and filters |
| Azure Functions / AWS Lambda | Serverless HTTP handlers | A hosting choice; ShopLite runs in containers |

## What I observed while building Week 1

1. FastEndpoints is closed by default (401), minimal APIs are open. Closed is the safer default.
2. A FastEndpoints POST with a request DTO expects a JSON body, so our body-less cancel returned 415
   until we used `EndpointWithoutRequest`.
3. FastEndpoints validators are singletons. Our FluentValidation scan also registered them as scoped,
   which broke startup until we filtered them out.
4. Swashbuckle can't see FastEndpoints. We moved to FastEndpoints.Swagger, which documents both.
5. The error formats differ; we configured `ResponseBuilder` so the UI handles only one.

## Sources

- Microsoft, *APIs overview*: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis
- FastEndpoints: https://fast-endpoints.com/
