# 4. Pages and URLs

> **Time:** 40 minutes. **Goal:** explain how one HTML page can have many "pages", and why our filters are in the URL.

## 4.1 Why a router?

The server sends one HTML page. Still, `/cart` and `/orders` must show different things, and Back, refresh and bookmarks must work.
**React Router** does that: it reads the URL and picks the component to show. It also changes the URL without loading a new page.

It is like routing in ASP.NET Core, but in the browser:

| ASP.NET Core | React Router |
|---|---|
| `MapGet("/products/{id}", ...)` | `<Route path="products/:id" element={<ProductDetailPage />} />` |
| Route value `id` | `useParams()` |
| `Request.Query["search"]` | `useSearchParams()` |
| `Results.Redirect(...)` | `useNavigate()` or `<Navigate />` |
| `_Layout.cshtml` with `@RenderBody()` | `Layout` with `<Outlet />` |
| `MapFallback` | `<Route path="*">` |

**Two different routers, two different jobs:** `/products/123` is a UI address, for people. `/api/products/123` is an API address, for JSON.

## 4.2 Our routes

From `App.tsx`, shortened:

```tsx
<Routes>
  <Route element={<Layout />}>
    <Route index element={<ProductListPage />} />              {/* / */}
    <Route path="products/:id" element={<ProductDetailPage />} />
    <Route path="cart" element={<CartPage />} />
    <Route path="*" element={<NotFoundPage />} />              {/* everything else */}
  </Route>
</Routes>
```

All routes are inside one route with `<Layout />`. So every page gets the header and footer. `Layout` has an `<Outlet />`: **the place where the
chosen page appears**. When you go from the list to the cart, only the outlet changes; the header stays, with the text in the search box.

## 4.3 Links

```tsx
<Link to="/cart">Cart</Link>       // changes the URL, the app keeps running
<a href="/cart">Cart</a>           // loads everything again; what was in memory is lost
```

Use `<Link>` inside the app. `<NavLink>` is a `<Link>` that knows when its page is open; our CSS colours it then.

When **code** decides to move, use one of these:

```tsx
const navigate = useNavigate();
void navigate('/?sort=newest');                    // in an event handler (ProductForm.tsx)

return <Navigate to={`/orders/${order.id}/confirmation`} replace />; // while rendering (CheckoutPage.tsx)
```

`replace` replaces the current entry in the browser's history. After ordering, Back doesn't return to the checkout.

## 4.4 Reading the URL

```tsx
const { id = '' } = useParams();                   // /products/:id
const [searchParams] = useSearchParams();          // ?search=mouse
const search = searchParams.get('search');         // 'mouse' or null
```

Everything from the URL is text, and anyone can edit it. So we treat it as untrusted input, as in an API:

```ts
const page = Number(searchParams.get('page'));
page: Number.isInteger(page) && page > 1 ? page : undefined, // "abc" or "-1" → first page
```

## 4.5 The URL is our state

`/?search=mouse&sort=-price&page=2` contains every filter. There is no `useState` for them.

- Refresh keeps the filters. Back undoes the last one. You can send the link to someone.
- There is only one copy of the truth.

What happens when you click **Books**:

```
click → setSearchParams(... categoryId=...) → the URL changes
      → components that read the URL render again
      → toProductsQuery() turns the URL into API arguments
      → RTK Query loads /api/products?CategoryId=...
```

`withFilter` in `filterParams.ts` also removes `page`: page 7 of all products means nothing in the list of books.

> **Try it.** Filter and sort, then copy the address into a new tab. You see the same list.

## 4.6 The search box: the hardest component

`SearchBox.tsx` waits until you stop typing before it searches. This is called **debounce**. Without it, "mouse" would send five requests.

```
type "m"  → show "m",  start a 300 ms timer
type "o"  → show "mo", stop the timer, start a new one
...
no key for 300 ms → put the text in the URL → the list loads once
```

| Piece | Why |
|---|---|
| `term` (state) | The box must show each letter at once |
| `timer` (`useRef`) | To stop the old timer. The page doesn't show it, so no render is needed |
| `navigate(...)` | Puts the text in the URL. The list does the rest |
| `replace: true` | Refining "mo" to "mouse" doesn't add a step to the history |
| The effect | Opening a product cancels a waiting search. Otherwise it would pull you back to the list |
| `if (urlSearch !== lastUrlSearch)` | The URL changed in another way, such as Back or the logo. Then the box must show the new text |

The last piece sets state while rendering, which is normally wrong. React allows it for this one case: adapting state to a changed input, inside
an `if` that is true only once. If you can't explain it yet, say what it is for. That's fine.

## 4.7 In production

If you refresh `/products/123`, the browser asks **the server** for that address. The server must answer with `index.html`, or you get a 404.
Vite does this in development. In Week 4 we set it up for production.

## 4.8 Version note

We use React Router 7, because version 8 needs React 19 and our plan says React 18. Older examples import from `react-router-dom`; in version 7
you import from `react-router`.

## Check yourself

1. What does React Router do?
2. What is `<Outlet />`?
3. Why `<Link>` and not `<a href>`?
4. Name two advantages of keeping filters in the URL.
5. What is debounce, and why do we need it?
6. Why does choosing a category remove `page` from the URL?
7. What does `replace` do after placing an order?

<details><summary>Answers</summary>

1. It shows the component that belongs to the URL, and changes the URL without a new page load.
2. The place in the layout where the chosen page appears.
3. `<a href>` starts the whole app again and loses what is in memory.
4. Refresh, Back and shared links work; there is only one copy of the truth.
5. Waiting until the user stops typing. Otherwise each letter would send a request.
6. The new list may have fewer pages, and you would see "No products found".
7. The checkout leaves the history, so Back doesn't return to it.
</details>

**Next:** [Server data and the cart](w2-5-server-data-and-cart.md)
