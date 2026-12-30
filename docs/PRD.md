# ShopLite: Product Requirements Document (PRD)

| | |
|---|---|
| Product | ShopLite: Product Catalog & Orders |
| Owner | Pankaj Gupta (Trainee 1) |
| Reviewers | Mentor, Vasantha Kumar (peer reviewer) |
| Program | .NET Trainee Program, 4 weeks (21 Dec 2026 – 15 Jan 2027) |
| Status | Draft v1 (20 Dec 2026) |
| Related | [TRD.md](TRD.md) (how), [TASKS.md](TASKS.md) (day-by-day plan) |

---

## 1. Why this product exists

ShopLite is a **training POC**, not a real store. Its job is to give a realistic business domain
in which to practise the stack named in two job descriptions (Infinx .NET Developer and Full Stack
Engineer, React + .NET, GCP):

- a .NET 10 backend that starts as one API and is **split into microservices** in Week 3,
- a React + TypeScript front end that is **split into micro-frontends** in Week 3,
- the production concerns around them: auth, caching, observability, containers and CI.

The product is deliberately small (catalog, cart, orders) so the learning goes into **how** it is
built, not into piling up features.

### 1.1 Goals

| # | Goal | How we know it is met |
|---|---|---|
| G1 | A shopper can find a product and place an order end to end | Live demo of browse → search → cart → place order → see it in "My orders" (Week 2) |
| G2 | The backend runs as separate Catalog and Orders services behind a gateway | Two services, two databases, one gateway URL (Week 3) |
| G3 | The app is secured and fast for repeat reads | JWT-protected order APIs; product list served from Redis on a repeat call (Week 3) |
| G4 | The app is production-ready in shape | `docker compose up` runs everything; CI green on every PR; a trace of "place order" visible across services (Week 4) |
| G5 | Every design choice can be explained | Mentor rubric "Understanding" = 4+ each week |

### 1.2 Non-goals (explicitly out of scope)

- Real payments, shipping, tax or multi-currency. All prices are in **INR**, tax included.
- User registration, password reset or a real identity provider. Weeks 3–4 use a **dev-only token endpoint** with seeded users.
- Product images upload/storage (an optional `imageUrl` text field is enough).
- Kubernetes, Helm, real cloud deployment (the plan's "Skip for now").
- Mobile app, SSR, SEO.
- Discounts, coupons, wish lists, reviews and ratings.

---

## 2. Users (personas)

| Persona | Who | What they need |
|---|---|---|
| **Shopper** | Anyone browsing the store | Find products quickly, add to a cart, place an order, see and cancel their orders |
| **Store Admin** | Staff maintaining the catalog | Create and edit products and categories, hide products, move orders through their statuses |
| **Mentor / reviewer** | Evaluates the demo | Clone the repo and run it with one command; read clear docs; see tests and CI pass |

Until Week 3 there is no login: everyone is treated as the single demo shopper, and admin screens
are open. From Week 3 the two roles are enforced with JWT.

---

## 3. Scope by week

| Week | Demo | Scope delivered |
|---|---|---|
| 1 | Thu 24 Dec | Catalog API (products, categories, search, paging), Orders API (place, view, cancel), PostgreSQL with migrations and seed data, 3+ unit tests |
| 2 | Thu 31 Dec | React UI: product list with search and filters, product detail, admin create/edit product, cart, checkout, My orders; 4+ component tests |
| 3 | Fri 8 Jan | Catalog and Orders as separate services with their own DBs, YARP gateway, .NET Aspire one-command run, JWT login and roles, Redis-cached product reads, shell + catalog micro-frontend, integration tests |
| 4 | Fri 15 Jan | Docker Compose, GitHub Actions CI, OpenTelemetry traces, health checks, HTTP resilience, architecture docs, (stretch) OrderPlaced event via Pub/Sub emulator |

---

## 4. User stories and acceptance criteria

Story IDs are referenced from [TASKS.md](TASKS.md) and should appear in commit messages and PR
descriptions, e.g. `feat(catalog): product search (US-02)`.

Priority: **M** = must have for that week's demo, **S** = should have, **C** = could have (stretch).

### 4.1 Catalog

#### US-01: Browse products (M, Week 1 API / Week 2 UI)
*As a shopper, I want to see a list of products page by page, so that I can browse what is on sale.*

- Only **active** products are shown to shoppers.
- Default page size 20; the client may ask for 1–50. A value outside that range returns **400**.
- Each item shows: name, price, category name, stock status ("In stock", "Only N left" when stock ≤ 5, "Out of stock").
- Default sort is by name A→Z. Supported sorts: `name`, `price`, `-price`, `newest`.
- The response includes `totalCount` and `totalPages` so the UI can render a pager.
- Empty catalog returns **200** with an empty list, not 404.

#### US-02: Search and filter products (M, Week 1 API / Week 2 UI)
*As a shopper, I want to search by name and filter by category and price, so that I find a product fast.*

- `search` matches product name or SKU, case-insensitive, partial match (e.g. "mou" finds "Wireless Mouse").
- `categoryId` filter; unknown category id returns an empty page (not an error).
- `minPrice` / `maxPrice` filters, inclusive; `minPrice > maxPrice` returns **400** with a clear message.
- Filters and search can be combined; paging applies after filtering.
- In the UI, typing in the search box waits ~300 ms after the last key before calling the API (debounce).

#### US-03: View product details (M)
*As a shopper, I want to open a product, so that I can read its description and stock before buying.*

- Shows name, SKU, description, price, category, stock status.
- Unknown or inactive product id returns **404** (ProblemDetails); the UI shows a "Product not found" page.

#### US-04: Create a product (M, Admin)
*As a store admin, I want to add a product, so that shoppers can buy it.*

- Required: `sku`, `name`, `price`, `stockQuantity`, `categoryId`. Optional: `description`, `imageUrl`.
- Validation (all errors returned together, as a **400** ProblemDetails with an `errors` map):
  - `sku`: 3–32 chars, letters, digits and dashes, stored upper-case, **unique** (duplicate → **409**).
  - `name`: 2–100 chars.
  - `price`: > 0 and ≤ 10,00,000, max 2 decimal places.
  - `stockQuantity`: 0–100,000.
  - `categoryId`: must exist (else **400** on that field).
- Success returns **201 Created** with a `Location` header and the created product.

#### US-05: Edit or hide a product (S, Admin)
*As a store admin, I want to change price, stock or details, or hide a product, so that the catalog stays correct.*

- Same validation as US-04. SKU cannot be changed after creation.
- If two admins edit the same product at once, the second save gets **409 Conflict** ("product was changed by someone else, reload") instead of silently overwriting (optimistic concurrency).
- "Delete" is a **soft delete**: the product is marked inactive, disappears from shopper lists, but old orders still show it.

#### US-06: Manage categories (M list / S create, Admin)
*As a store admin, I want product categories, so that shoppers can filter by them.*

- List all categories with product counts (shopper and admin).
- Create a category: name 2–80 chars, unique (case-insensitive), duplicate → **409**.
- Seed data provides at least 5 categories and 2,000 products (50 hand-written, the rest generated; Week 1 review).

### 4.2 Cart (front end only)

#### US-07: Manage my cart (M, Week 2)
*As a shopper, I want to add products to a cart and change quantities, so that I can buy several items at once.*

- Add from list or detail page; adding an item already in the cart increases its quantity.
- Change quantity (1 – available stock) or remove an item.
- Cart shows line totals and a grand total, formatted as `₹1,299.00`.
- The cart survives a page refresh (saved in the browser's localStorage).
- The cart lives only in the browser; prices shown are **indicative**. The server recalculates the final price on order (US-08).
- Out-of-stock products cannot be added (button disabled).

### 4.3 Orders

#### US-08: Place an order (M, Week 1 API / Week 2 UI)
*As a shopper, I want to place an order for my cart, so that I can buy the products.*

- Request contains only `productId` and `quantity` per line; **the client never sends prices**.
- 1–20 lines per order, quantity 1–100 per line; duplicate product ids in one request are merged.
- The server:
  1. loads the current price and name of each product from the Catalog,
  2. checks every line has enough stock (all-or-nothing: if any line is short, nothing is reserved),
  3. reduces stock for every line,
  4. saves the order with status **Pending**, a human-readable number (e.g. `SL-20261224-0007`), and a **snapshot** of each product's name and unit price.
- Errors: unknown or inactive product → **404**/**400**; not enough stock → **409** naming the product(s) and available quantity.
- Success → **201 Created** with the full order. The UI clears the cart and shows a confirmation with the order number.

#### US-09: View my orders (M)
*As a shopper, I want to see my past orders, so that I can check what I bought and its status.*

- List is newest first, paged (default 10), showing number, date, item count, total, status.
- Detail shows every line (name, unit price, quantity, line total) and the total.
- A shopper can only see **their own** orders; another user's order id returns **404** (not 403, so ids cannot be probed).

#### US-10: Cancel my order (S)
*As a shopper, I want to cancel an order I placed by mistake.*

- Allowed only while status is **Pending**; otherwise **409** with the reason.
- Cancelling puts the stock back for every line.

#### US-11: Move an order through its statuses (S, Admin, Week 3)
*As a store admin, I want to confirm, ship and deliver orders.*

- Allowed transitions: Pending → Confirmed → Shipped → Delivered; Pending or Confirmed → Cancelled.
- Any other transition returns **409** naming the current and requested status.
- Admin can list all orders and filter by status.

### 4.4 Access and platform

#### US-12: Sign in (M, Week 3)
*As a user, I want to sign in, so that my orders are mine and admin actions are protected.*

- Dev-only sign-in with seeded users: `shopper1`, `shopper2` (role **Shopper**) and `admin1` (role **Admin**).
- Successful sign-in returns a JWT valid for 60 minutes; the UI keeps it in memory/session storage and sends it on every API call.
- Without a token, order endpoints return **401**; a shopper calling an admin endpoint gets **403**.
- The UI hides admin screens from shoppers and redirects to sign-in when the token expires.

#### US-13: Fast product browsing (S, Week 3)
- Repeat requests for the same product list or product detail are served from **Redis** cache.
- After an admin changes a product, shoppers see the change on their next request (no stale data after an edit).

#### US-14: Run it with one command (M, Weeks 3–4)
*As a reviewer, I want to run the whole system from a clean clone with one command.*

- Week 3: `dotnet run --project src/ShopLite.AppHost` starts DBs, Redis, services, gateway and UIs, with the Aspire dashboard.
- Week 4: `docker compose up` does the same without the .NET SDK.
- README lists prerequisites and exact steps; nothing else needs to be installed or configured by hand.

#### US-15: Every change is checked automatically (M, Week 4)
- Every PR runs build + backend tests + frontend tests + Docker build in GitHub Actions.
- The README shows a CI status badge; `main` requires the check to pass.

#### US-16: See what happened to an order (M, Week 4)
- One "place order" request is visible as a single **trace** across gateway → Orders → Catalog → DB in the Aspire dashboard.
- Each service exposes `/health` (ready) and `/alive` (live).
- If Catalog is slow or down, Orders retries briefly, then fails fast with a clear **503** instead of hanging (resilience).

#### US-17: Publish an OrderPlaced event (C, Week 4 stretch)
- After an order is saved, an `OrderPlaced` event is published to a Pub/Sub topic (emulator) and a small subscriber logs it.

---

## 5. Non-functional requirements

| Area | Requirement |
|---|---|
| Performance | Product list and detail respond in < 300 ms (p95) on a dev laptop with seed data; < 50 ms when served from cache |
| Data integrity | Stock never goes below zero, even with two orders at the same moment |
| Security | No secrets or connection-string passwords in the repo; JWT key from user-secrets / env vars; admin endpoints enforce the Admin role on the server, not only in the UI |
| API quality | Every endpoint is in the OpenAPI document; all errors use ProblemDetails; consistent status codes (see TRD §5.1) |
| Code quality | Builds with zero warnings (warnings are errors); nullable reference types on; small focused PRs |
| Testing | Unit tests for business rules; integration tests for API + DB from Week 3; component tests for UI; CI green |
| Usability | UI works on a 1280px laptop screen; loading, empty and error states are shown, never a blank page |
| Operability | Structured logs with a trace id on every request; health endpoints; one-command run |
| Accessibility | Form inputs have labels; buttons are reachable by keyboard (React Testing Library queries by role/label enforce this) |

---

## 6. Success measures for the program

The mentor scores each weekly demo 1–5 on four criteria (see Summary sheet):

| Criterion | What a 5 looks like | How this PRD helps |
|---|---|---|
| Working demo | Runs from a clean clone via README; shown live | US-14, demo script per week |
| Code quality | Clear layering, DI used well, no secrets, small PRs | TRD §3–§4 |
| Tests | Meaningful unit + integration tests; CI green | Acceptance criteria above become test cases |
| Understanding | Explains design choices and AI-generated code | TRD §10 decision records |

Target: **average ≥ 4** across the 4 demos, **0 weeks blocked** for more than a day.

---

## 7. Assumptions and open questions

| # | Item | Status |
|---|---|---|
| A1 | Single currency (INR), prices tax-inclusive | Assumed |
| A2 | No real payment: an order is "placed" as soon as stock is reserved | Assumed |
| A3 | Weeks 1–2 have no login; one fixed demo shopper id is used | Assumed, replaced in Week 3 |
| Q1 | Should the repo live in a company GitHub org instead of the personal account? | Ask mentor |
| Q2 | Is the GCP Pub/Sub stretch (US-17) expected, or nice to have? | Ask mentor in Week 3 review |
| Q3 | Mentor and peer GitHub usernames for collaborator access | Pending |

---

## 8. Glossary

| Term | Meaning |
|---|---|
| SKU | Stock Keeping Unit: unique product code, e.g. `KB-MECH-001` |
| Soft delete | Marking a row inactive instead of removing it |
| Snapshot | Copying product name and price into the order line so later price changes do not change old orders |
| Optimistic concurrency | Detect conflicting edits at save time using a version column, instead of locking rows |
| Micro-frontend | A separately built UI piece (e.g. the catalog) loaded at runtime into a shell app |
| ProblemDetails | Standard JSON error format (RFC 9457) used by ASP.NET Core |
