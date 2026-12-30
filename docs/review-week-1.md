# Week 1 demo: review feedback and answers

| # | Feedback | Status |
|---|---|---|
| 1 | Why .NET 8 when .NET 10 is out? | Done: moved to .NET 10 |
| 2 | How do we track Claude's weekly cost? | Done: [claude-cost.md](claude-cost.md) updates itself, from Week 2 |
| 3 | Why only 51 products? | Done: 2,050 by default, configurable up to 100,050 |
| 4 | Why minimal APIs or FastEndpoints, and what else exists? | Done: [comparison rewritten](fastendpoints-vs-minimal-apis.md) |

## 1. Why .NET 8?

The training plan and job descriptions name .NET 8. That explains the choice but doesn't justify keeping it:
**.NET 8 support ended on 10 November 2026**, so it no longer gets security fixes.

| Version | Type | Support ends |
|---|---|---|
| .NET 8 | LTS | 10 Nov 2026 (ended) |
| **.NET 10** | **LTS** | **14 Nov 2028** |
| .NET 11 | STS | 14 Nov 2028 |

Source: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core

**Decision: moved to .NET 10** (ADR-009). .NET 11 has the same end date but is only weeks old.

**What changed:** the target framework and package versions, with no C# code changes. The updated packages brought
in `YamlDotNet` 16.3.0, which has a known vulnerability, so we pin the fixed version 18.1.2.

## 3. Why only 51 products?

50 were hand-written demo products and one was created during testing. That is enough to show features but
not performance. `CatalogBulkSeeder` now adds 2,000 generated products in Development. To try more:

```powershell
$env:Catalog__GeneratedProductCount = 100000; dotnet run --project src/ShopLite.Api
```

Products are only ever added. To go back down, reset the local database (`docker compose down -v`, which
also deletes local orders).

**Measured on 29 Dec, before the index fix** (.NET 8, local laptop, Debug build, 60 requests one after another, p50 / p95 in ms):

| Request | 50 products | 2,050 | 100,050 |
|---|---|---|---|
| First page | 6.3 / 7.5 | 5.7 / 6.7 | 22.3 / 25.7 |
| Search "mouse" | 6.7 / 9.2 | 12.5 / 16.1 | 86.2 / 106.9 |
| Search, very specific | 2.8 / 3.4 | 5.9 / 6.8 | **128.3 / 212.0** |
| Sort by price | 2.8 / 3.1 | 3.9 / 4.4 | 39.7 / 43.3 |
| Last page | 3.1 / 3.6 | 8.4 / 9.2 | 105.9 / 122.2 |

What this shows:

- **2,000 products are still fast**, because the API returns 20 rows at a time. Slowness appears near 100,000.
- Everything is inside the 300 ms target (PRD §5), but these are single-user numbers, not a load test.
- **Found and fixed: the search index wasn't used.** Search checks `name OR sku`, and only `name` had a trigram
  index, so PostgreSQL read all 100,050 rows. The new `ix_products_sku_trgm` index fixes that (table below).
- **The last page is slow** because `OFFSET` reads and discards all earlier rows. Keyset paging would fix it,
  but it loses "jump to page N".

**After the index fix, on .NET 10** (100,050 products, same method):

| Request | Before | After |
|---|---|---|
| Search, very specific | 128.3 / 212.0 | **7.6 / 8.6** |
| Search "mouse" | 86.2 / 106.9 | **15.8 / 18.2** |
| First page | 22.3 / 25.7 | 12.8 / 17.0 |
| Sort by price | 39.7 / 43.3 | 50.8 / 54.6 |
| Last page | 105.9 / 122.2 | 109.2 / 145.3 |

Only the two searches are explained by the index. Treat the other differences as normal variation between runs.

## Found later while building the Week 2 UI

- **`?page=abc` returned 500 in Development; now 400.** `ShopLiteExceptionHandler` didn't recognise ASP.NET's
  `BadHttpRequestException`. Broken JSON sent to `POST /api/products` had the same problem.
- **Every generated "Mouse" was out of stock.** The stock pattern repeated in step with the product type. New
  databases are correct. If you already seeded the 2,000 products, reset with `docker compose down -v` (this also
  deletes local orders), because the seeder never changes existing products.
