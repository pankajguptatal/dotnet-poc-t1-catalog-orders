# Minimal APIs vs FastEndpoints: what I observed building ShopLite Week 1 (ADR-003)

| | Minimal APIs (Catalog) | FastEndpoints (Orders) |
|---|---|---|
| Code shape | Static handler methods + `MapGroup` | One class per endpoint (REPR), one folder per use case |
| Setup | Built into ASP.NET Core | NuGet package, `AddFastEndpoints()` + `UseFastEndpoints()` |
| Validation | Had to write `ValidationFilter<T>` and attach it per endpoint | `Validator<T>` auto-discovered and run, nothing to attach |
| Auth default | Open | **Closed**: every endpoint needed `AllowAnonymous()` this week |
| Binding | Parameters (route/query/body/DI) | One request DTO; DI via constructor |
| Error format | ASP.NET ValidationProblemDetails | Own format by default; configured `ResponseBuilder` to match Catalog |
| Swagger | Swashbuckle couldn't see FastEndpoints → switched to FastEndpoints.Swagger (NSwag), which documents both | Same |
| Felt best for | A few simple CRUD endpoints | Many endpoints, each with its own rules, summaries and (Week 3) policies |

**Conclusion:** business logic lives in services/entities either way, so the choice is about
organising endpoints. For a large module I'd pick FastEndpoints; for a small one, minimal APIs.
