# AI-assisted work log

Ground rule 6: AI tools are allowed, but every line must be explainable. This log feeds the
"AI-assisted parts" section of each weekly PR.

## Week 1

| Date | Task(s) | Files | What the AI did | What I did |
|---|---|---|---|---|
| 20–21 Dec | T0.04, notes | `docs/PRD.md`, `docs/TRD.md`, `docs/TASKS.md`, `docs/notes/*` | Drafted planning docs and learning notes | Reviewed, asked questions |
| 22 Dec | T1.03–T1.08 | Solution, `Directory.*.props`, `Program.cs`, `Common/*`, `Catalog/Domain/*`, `ProductTests.cs` | Wrote skeleton, domain model, unit tests | Built, fixed analyzer issues with Claude, reviewed |
| 22 Dec | T1.11–T1.15 | `docker-compose.yml`, `.env.example`, `Catalog/Data/*`, `Catalog/Contracts/*`, `Catalog/Endpoints/*`, `Program.cs` | Wrote Postgres setup, DbContext, configurations, seeder, GET endpoints | Read and reviewed every file, generated the migration, ran and tested |
| 23 Dec | T1.17–T1.19, T1.21–T1.22 | `Common/LikePattern.cs`, `Common/ValidationFilter.cs`, `Catalog/Contracts/*` (search, create, stock), `Catalog/Validation/*`, `Catalog/Services/StockService.cs`, `ProductEndpoints.cs`, `Orders/Domain/*`, `Orders/Data/*`, `Orders/Services/*`, `Program.cs`, `OrderTests.cs`, `LikePatternTests.cs` | Wrote search/paging, validation filter + validators, create with 409, atomic stock reservation, Orders domain + DbContext, tests | Reviewed each file, generated both migrations, tested in Swagger and psql |
