# CLAUDE.md: project conventions for AI assistants

## Project
ShopLite: Product Catalog & Orders. 4-week .NET training POC. The trainee must be able to explain every line, so prefer clear, idiomatic code over clever code.

## Stack
- .NET 10 (net10.0), C# latest, nullable enabled, warnings as errors
- ASP.NET Core: Catalog via minimal APIs + OpenAPI; Orders via FastEndpoints
- EF Core + Npgsql (PostgreSQL); migrations live in each service project
- Tests: MSTest + NSubstitute (unit), WebApplicationFactory (integration)
- Frontend: React 18 + TypeScript, Vite, React Router, Redux Toolkit / RTK Query, Vitest + RTL + MSW
- Later weeks: YARP gateway, JWT bearer, Redis (IDistributedCache), .NET Aspire, OpenTelemetry, Docker Compose, GitHub Actions

## Conventions
- File-scoped namespaces, one type per file, `_camelCase` private fields, `Async` suffix
- Constructor DI (primary constructors OK); no service locator
- Pass `CancellationToken` through all async calls
- Return `ProblemDetails` for errors; validate inputs at the edge
- Read queries use `AsNoTracking()` + projections to DTOs; never return EF entities from APIs
- Config through the options pattern; no secrets in appsettings (use user-secrets / env vars)
- Conventional Commits; small focused PRs

## Commands
- Build: `dotnet build`
- Test: `dotnet test`
- Frontend: `cd frontend && npm install && npm run dev`

## Do not
- Commit secrets, connection strings with passwords, or client data
- Add packages not in the stack above without noting why in the PR
