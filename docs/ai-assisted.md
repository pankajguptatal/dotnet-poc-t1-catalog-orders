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
| 23 Dec (eve) | T1.23–T1.30 | `Orders/Endpoints/*` (FastEndpoints), `Orders/Services/*` (OrderService, results, order numbers), `Orders/Contracts/*`, `Program.cs` (FastEndpoints + Swagger switch), `OrderServiceTests.cs`, `docs/demo-week-1.md`, `docs/pr-week-1.md`, `docs/fastendpoints-vs-minimal-apis.md`, learning note | Wrote Orders API, service, tests, demo script, PR draft | Reviewed, ran, tested every endpoint, rehearsed the demo |
| 24 Dec | Review fix | `*Configuration.cs` (Catalog + Orders) | Named all indexes explicitly after Vasantha's review comment (same names as the migrations, so no new migration) | Verified `dotnet ef migrations has-pending-model-changes` reports none |

## Week 2

| Date | Task(s) | Files | What the AI did | What I did |
|---|---|---|---|---|
| 29 Dec | T2.03–T2.06 (Monday's work, one day late) | `frontend/shop-web/*` | Scaffolded the Vite app (React 18, TypeScript 6.0, ESLint + Prettier), wrote layout, search box, product list and dev proxy; checked it in a headless browser | _To fill in after review_ |
| 29 Dec | Week 1 review feedback | `CatalogBulkSeeder.cs`, `CatalogBulkSeederTests.cs`, `CatalogOptions.cs`, `CatalogDatabaseInitializer.cs`, `Directory.*.props`, `AddProductSkuTrigramIndex`, `scripts/update-claude-cost.mjs`, `docs/review-week-1.md`, `docs/claude-cost.md`, `docs/fastendpoints-vs-minimal-apis.md` | Wrote the bulk seeder and docs, measured latency, moved the solution to .NET 10, added the SKU search index and the cost script | _To fill in after review_ |
| 29 Dec | T2.07–T2.11 | `frontend/shop-web/src/*`, `docs/notes/w2-4-pages-and-urls.md` | Wrote routes, URL filters with debounced search, pager, product detail, shared empty/error states and the learning note; checked them in a headless browser | _To fill in after review_ |
| 29 Dec | T2.13–T2.17 | `frontend/shop-web/src/*`, `RequiredPropertiesSchemaProcessor.cs`, order endpoints (names), `CreateProductRequestValidator.cs` (message names), `docs/notes/w2-5-server-data-and-cart.md` | Wrote the generated API client, store, cart, checkout, My orders, product form and the learning note; checked the full flow in a headless browser | _To fill in after review_ |
| 29 Dec | T2.19–T2.21, T2.23 | `frontend/shop-web/src/**/*.test.*`, `src/test/*`, `README.md`, `docs/demo-week-2.md`, `docs/pr-week-2.md`, `docs/images/*`, `docs/notes/w2-7-testing.md` | Wrote the test setup, 18 tests, screenshots, demo script, PR draft and the learning note; checked that the tests fail when the app is broken on purpose | _To fill in after review_ |
| 29 Dec | UI redesign (own review feedback) | `frontend/shop-web/src/styles/*`, `Icon.tsx`, `ProductImage.tsx`, `QuantityStepper.tsx`, `OrderStatusBadge.tsx`, all pages, `public/images/products/*`, `ProductImageSeeder.cs` + tests | Analysed the old design, wrote the new one with phone layouts, selected free-licence photos with credits, retook the screenshots; checked every page in a headless browser at two sizes | Found the design problems and chose the colour and image options. _Rest to fill in after review_ |
| 30 Dec | Learning notes (T2.01, T2.02, T2.07, T2.12, T2.18) | `docs/notes/w2-*.md` | Rewrote the Week 2 notes for a backend developer new to React: nine notes that replace the five earlier ones, with exercises; tried the exercise solutions in the app | Asked for beginner-friendly notes. _Rest to fill in after review_ |
