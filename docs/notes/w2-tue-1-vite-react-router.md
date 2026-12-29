# Week 2 · Tue · T2.07: Vite + React Router

> Time box: **1.5 hours**. Every example points at real code in `frontend/shop-web/src`.
> Skip for now: server-side rendering and React Router's framework mode.

## 1. Vite in three facts

| Topic | What to know |
|---|---|
| **Dev proxy** | `vite.config.ts` forwards `/api/*` to the .NET API, so the browser sees one origin and needs no CORS. Dev only: it doesn't exist in the production build |
| **Env vars** | `import.meta.env.VITE_XYZ`. Only names starting with `VITE_` reach the browser. They are copied into the public JavaScript, so **never put a secret there** |
| **Build output** | `npm run build` type-checks, then writes plain HTML, JS and CSS to `dist/`. File names contain a hash, so browsers can cache them safely |

`import.meta.env.DEV` is true under `npm run dev`. We need no env vars yet, because the proxy handles the API address.

## 2. Why a router?

The server sends one HTML page. React Router reads the URL and decides which component to show, without
reloading the page.

| React Router | ASP.NET Core idea | Our code |
|---|---|---|
| `<BrowserRouter>` | `app.UseRouting()` | `main.tsx` |
| `<Routes>` / `<Route>` | `MapGet("/products/{id}")` | `App.tsx` |
| Layout route + `<Outlet />` | `_Layout.cshtml` + `@RenderBody()` | `Layout.tsx` |
| `useParams()` | Route values | `ProductDetailPage.tsx` |
| `useSearchParams()` | `Request.Query` | `ProductListPage.tsx` |
| `useNavigate()` | `Results.Redirect` | `SearchBox.tsx` |
| `<Route path="*">` | `MapFallback` | `NotFoundPage.tsx` |

- **`<Link>`, not `<a href>`:** a link changes the URL and keeps the app running. `<a href>` reloads everything and
  loses state held in memory.
- **`<Link>` or `useNavigate`?** Use a link when the user clicks to go somewhere: it works with the keyboard and "open
  in new tab". Use `useNavigate` when code decides, such as after a search delay.
- **Production:** the web server must return `index.html` for unknown paths, or refreshing `/products/123` gives a
  404. Vite does this in dev; we set it up in nginx in Week 4.

## 3. The URL is the state

`/?search=mouse&categoryId=...&sort=-price&page=2` holds every filter. There is no `useState` for them.

- Refresh, Back, bookmarks and sharing a link all work without extra code.
- One source of truth: a copy in `useState` could disagree with the URL.
- **Changing a filter removes `page`**, because page 7 of the old results means nothing in the new ones
  (`withFilter` in `filterParams.ts`).
- **Anyone can edit a URL, so treat it as untrusted input.** `?page=abc` falls back to page 1 (`toProductsUrl`).

## 4. Debounce: the one exception

The search box has its own `term` state, because the text changes on every key but the URL should not.

1. Each key press updates `term` and restarts a 300 ms timer (US-02).
2. When typing stops, the timer puts the text in the URL.
3. The URL change makes the list load. Typing "mouse" sends one request, not five.

Three details worth explaining in the demo:
- **`useRef` for the timer:** it survives re-renders, and changing it doesn't cause one.
- **Cleanup on `location.key`:** if you type and then quickly open a product, the waiting search is cancelled.
- **`replace: true`:** refining a search doesn't fill the Back button's history.

## 5. One hook for loading data

Three components load data, so the effect from Monday moved into `useFetch<T>(url)`.

It stores each result **with its URL**. If the URL has changed, the old result no longer matches and the hook
returns `loading`. That replaces Monday's `key={search}` trick. On Wednesday, RTK Query replaces this hook and
adds caching.

A 404 on the detail page is a normal answer ("Product not found"), not a crash, so `LoadState` now carries
`httpStatus`.

## 6. Version note

React Router 8 needs React 19. We use **version 7**, the last one that supports React 18. In version 7 you import from
`react-router`; the older `react-router-dom` package only re-exports it.

## 7. Self-check

1. Why must a secret never go in a `VITE_` variable?
2. What does `<Outlet />` do?
3. Why are filters in the URL and not in `useState`?
4. Why does `SearchBox` still need `useState`?
5. What would go wrong if changing the category kept `page=7`?
6. Why is the timer in `useRef` and not `useState`?
7. How does `useFetch` avoid showing old products after the URL changes?

<details><summary>Answers</summary>

1. It is copied into JavaScript files that anyone can read.
2. It marks where a layout shows the matching child route.
3. Refresh, Back and sharing work, and there is one source of truth.
4. The box changes on every key; the URL should change only after 300 ms.
5. The new results may have fewer than 7 pages, so the user would see "No products found".
6. Changing it must not re-render, and it must survive re-renders.
7. The result is stored with its URL; if they don't match, it returns `loading`.
</details>

## Resources

- React Router: https://reactrouter.com/
- Vite env variables: https://vite.dev/guide/env-and-mode
