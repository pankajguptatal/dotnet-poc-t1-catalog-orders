# PR: Week 2: React UI end to end

<!-- The text of the GitHub PR description. -->

## What
The React shop for ShopLite (`frontend/shop-web`), tasks T2.03–T2.21 in `docs/TASKS.md`.

- Product list with search, category filter, sorting and paging; product detail (US-01, US-02, US-03)
- Create a product, with the server's errors next to each field (US-04)
- Cart saved in the browser (US-07), checkout with a clear "not enough stock" message (US-08)
- My orders, order detail, cancel (US-09, US-10)
- Product photos with an icon fallback; layouts for desktop and phone
- 20 front-end tests
- Learning notes for backend developers new to React: start at `docs/notes/w2-0-start-here.md`

## Why / design notes
- **Generated API client:** `npm run codegen` builds typed hooks from Swagger, so an API change breaks the build, not the page.
- **State:** server data in RTK Query, the cart in a Redux slice, filters in the URL.
- **Prices never leave the browser:** checkout sends product ids and quantities only.
- **Small API changes** for the generator: required properties and short order endpoint names in Swagger, clearer validation messages.
- **Styling:** plain CSS with shared variables (`src/styles`), no framework. The Inter font file is stored in the project.
- **Photos:** 47 files, CC0, public domain or CC BY; authors and sources in `public/images/products/CREDITS.md`.
  `ProductImageSeeder` assigns them to the demo products, also in existing databases.
- **Moved to Week 3:** product edit, together with its API (T1.20, US-05).

New packages, all in the planned stack: `@reduxjs/toolkit`, `react-redux`, `react-router`, and for development
`@rtk-query/codegen-openapi`, `vitest`, `@testing-library/*`, `msw`, `jsdom` (the simulated browser Vitest needs).

## How to run / test
```powershell
copy .env.example .env      # set POSTGRES_PASSWORD
docker compose up -d postgres
dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5433;Database=shoplite;Username=shoplite;Password=<.env value>" --project src/ShopLite.Api
dotnet test ShopLite.slnx
dotnet run --project src/ShopLite.Api     # terminal 1: migrates + seeds

cd frontend/shop-web                      # terminal 2
npm install
npm run dev          # http://localhost:5173
npm test
npm run lint
npm run build
```

## Screenshots
See "What it looks like" in the README.

## AI-assisted parts
Claude (AI assistant) wrote most of the code, tests and notes. Details per day and file: `docs/ai-assisted.md`.

## Checklist
- [x] Builds with no warnings (`dotnet build`, `npm run build`, `npm run lint`)
- [x] Tests passing (`dotnet test`, `npm test`)
- [x] README run steps updated
- [x] No secrets or client data committed
- [ ] Trainee Tracker updated (status + PR link)
- [ ] Peer review requested (Vasantha)
