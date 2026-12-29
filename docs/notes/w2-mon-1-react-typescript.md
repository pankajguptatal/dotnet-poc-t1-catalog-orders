# Week 2 · Mon · T2.01–T2.02: React 18 + TypeScript (for a .NET developer)

> Time box: **2.5 hours** reading + small experiments, then build T2.03–T2.06.
> Focus: function components, props, state, effects (and when NOT to use them), lists and keys,
> controlled forms, typing all of it with TypeScript.
> Skip for now: class components, Create React App, Next.js.

---

## 0. The mental model in one paragraph

A React app is a **tree of functions**. Each function (a *component*) takes inputs (*props*) and
returns a description of the UI (*JSX*). When some data changes (*state*), React calls the
affected functions again and updates only the parts of the page that actually changed.

You never write "find the element and change its text" (that's the jQuery way Vasantha uses in
Week 2). You write "given this data, the UI looks like this", and React does the DOM updates.

| React idea | Closest .NET idea | Difference that matters |
|---|---|---|
| Component | Razor partial / Blazor component | It's just a function, re-run on every render |
| Props | Method parameters / Blazor `[Parameter]` | Read-only for the component |
| State (`useState`) | A field on a Blazor component | Changing it re-renders the component |
| JSX | Razor markup | JavaScript expressions in `{ }` instead of `@` |
| `useEffect` | `OnInitializedAsync` / event subscriptions | For syncing with things *outside* React only |
| Context | Scoped DI service | Data available to a whole subtree |
| Redux store (Wed) | Singleton app state | One place for shared client state |

---

## 1. Components and JSX

```tsx
// src/components/Money.tsx
type MoneyProps = {
  amount: number;
};

export function Money({ amount }: MoneyProps) {
  const formatted = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(amount);
  return <span className="money">{formatted}</span>;   // ₹3,499.00
}
```

```tsx
// Using it
<Money amount={3499} />
```

JSX rules that trip up newcomers:
- `className`, not `class` (`class` is a reserved word in JavaScript).
- `{ }` holds any JavaScript **expression**: `{product.name}`, `{price * qty}`, `{isAdmin && <AdminLink />}`. Not statements (no `if` or `for` inside `{ }`).
- A component must return **one** root element. Wrap siblings in `<>...</>` (a *fragment*, which adds no extra DOM node).
- Component names start with a **capital** letter (`<ProductCard />`); lower-case tags are HTML (`<div>`).
- Self-close empty tags: `<img src={url} alt="" />`.

Conditional rendering, the three usual forms:
```tsx
{isLoading && <Spinner />}                                   // show or nothing
{product.stockQuantity === 0 ? <OutOfStock /> : <AddButton />} // either/or
if (error) return <ErrorMessage error={error} />;              // early return, before the main JSX
```

---

## 2. Props: typed inputs

```tsx
// src/features/products/ProductCard.tsx
type ProductCardProps = {
  name: string;
  price: number;
  stockStatus: 'InStock' | 'LowStock' | 'OutOfStock';   // string union = like a C# enum, but just strings
  stockQuantity: number;
  onAddToCart?: () => void;                             // optional callback prop (? = may be undefined)
};

export function ProductCard({ name, price, stockStatus, stockQuantity, onAddToCart }: ProductCardProps) {
  return (
    <article className="product-card">
      <h3>{name}</h3>
      <Money amount={price} />
      <StockBadge status={stockStatus} quantity={stockQuantity} />
      <button type="button" onClick={onAddToCart} disabled={stockStatus === 'OutOfStock'}>
        Add to cart
      </button>
    </article>
  );
}
```

- **Props are read-only.** A component never changes its own props, the same way a method doesn't reassign the caller's variables.
- **Data flows down, events flow up.** The parent passes data down as props; the child tells the parent something happened by calling a callback prop (`onAddToCart`). Like raising an event in C#.
- The string union `'InStock' | 'LowStock' | 'OutOfStock'` matches the strings the API sends (we made enums serialize as strings last week for exactly this reason). TypeScript will reject `stockStatus="Instock"` (typo) at compile time.

`type` vs `interface`: for props either works. This project uses `type` everywhere for consistency.

---

## 3. State: data that changes over time

```tsx
import { useState } from 'react';

export function QuantityPicker({ max }: { max: number }) {
  const [quantity, setQuantity] = useState(1);        // TypeScript infers number

  return (
    <div>
      <button type="button" onClick={() => setQuantity(q => Math.max(1, q - 1))}>−</button>
      <span>{quantity}</span>
      <button type="button" onClick={() => setQuantity(q => Math.min(max, q + 1))}>+</button>
    </div>
  );
}
```

How it works, step by step:
1. First render: `useState(1)` returns `[1, setQuantity]`.
2. Click "+": `setQuantity(...)` **schedules** an update. React calls `QuantityPicker` again.
3. Second render: `useState(1)` now returns `[2, setQuantity]`. React remembers state between calls; the `1` is only the initial value.

Rules worth memorising:
- **Never mutate state directly.** `quantity++` does nothing visible. Arrays/objects: create new ones.
  ```tsx
  setItems([...items, newItem]);                       // add
  setItems(items.filter(i => i.id !== id));            // remove
  setItems(items.map(i => i.id === id ? { ...i, qty: 3 } : i));   // update one
  ```
  React compares by reference (`Object.is`), like `ReferenceEquals` in C#. Same reference = "nothing changed" = no re-render.
- **Use the updater form** `setQuantity(q => q + 1)` when the new value depends on the old one. Several updates in one click are batched; the updater always sees the latest value.
- **Hooks only at the top level** of a component: never inside `if`, loops or nested functions. React identifies each hook by its call order.
- **Derive, don't store.** If a value can be calculated from props/state, calculate it during render:
  ```tsx
  const total = items.reduce((sum, i) => sum + i.price * i.qty, 0);   // ✅ derived
  // ❌ const [total, setTotal] = useState(0) + an effect to keep it in sync
  ```

Typing state when TypeScript can't infer it:
```tsx
const [selectedId, setSelectedId] = useState<string | null>(null);
const [products, setProducts] = useState<ProductSummary[]>([]);
```

---

## 4. Effects: syncing with the outside world (and when NOT to use them)

`useEffect` runs **after** React has updated the page, to sync with something outside React:
the network, a timer, `localStorage`, a browser API.

```tsx
useEffect(() => {
  const controller = new AbortController();            // like CancellationTokenSource

  fetch(`/api/products?search=${encodeURIComponent(search)}`, { signal: controller.signal })
    .then(response => response.json())
    .then((data: PagedResult<ProductSummary>) => setProducts(data.items))
    .catch(error => { if (error.name !== 'AbortError') setError(error); });

  return () => controller.abort();                     // cleanup: cancel if search changes or component unmounts
}, [search]);                                          // dependency array: re-run when search changes
```

The dependency array:
| Array | Runs |
|---|---|
| `[search]` | After first render, and again whenever `search` changes |
| `[]` | Once after the first render |
| *(missing)* | After **every** render: almost always a bug |

The **cleanup function** is the `Dispose()` of an effect. Here it cancels the old request when the
user types again, so a slow old response can't overwrite a newer one (a real race condition in
search boxes).

**React 18 + Development + `StrictMode`** runs every effect **twice** on mount (mount → cleanup →
mount) to flush out missing cleanups. You'll see two `/api/products` calls in the Network tab.
That's expected and only happens in development.

**When NOT to use an effect** (the most common React mistake):
| Situation | ❌ With an effect | ✅ Instead |
|---|---|---|
| Value calculated from other state | Effect that `setTotal(...)` | Calculate during render |
| Reacting to a click | Effect watching a "clicked" flag | Do it in the `onClick` handler |
| Fetching server data across the app | `useEffect` + `useState` everywhere | **RTK Query** (Wednesday): caching, loading flags, refetching for free |

Today's single `fetch` in an effect is deliberate: you feel the pain on Monday so you appreciate
RTK Query on Wednesday.

---

## 5. Loading, error and data: modelling with a discriminated union

A fetch has three possible states. Three separate booleans allow impossible combinations
(`isLoading && error && data`). A **discriminated union** makes them impossible:

```ts
type LoadState<T> =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; data: T };
```

```tsx
const [state, setState] = useState<LoadState<PagedResult<ProductSummary>>>({ status: 'loading' });

switch (state.status) {
  case 'loading': return <Spinner />;
  case 'error':   return <ErrorMessage message={state.message} />;   // TS knows .message exists here
  case 'success': return <ProductGrid products={state.data.items} />; // and .data exists here
}
```

This is the same idea as the C# `switch` on `PlaceOrderStatus` last week: TypeScript **narrows**
the type inside each `case`, like pattern matching.

---

## 6. Lists and keys

```tsx
<ul className="product-grid">
  {products.map(product => (
    <li key={product.id}>
      <ProductCard {...product} />
    </li>
  ))}
</ul>
```

- `key` tells React which item is which between renders, like a primary key. With a stable `key`,
  React can reorder, insert and delete efficiently and keep each item's state attached to the right item.
- Use the **id** from the API. **Never the array index** for lists that change (sorting, filtering):
  React would reuse the wrong component's state, e.g. a quantity typed into product 1 ends up on product 2 after sorting.
- `{...product}` spreads the object's fields as props (convenient when names match).

---

## 7. Forms: controlled inputs

A **controlled** input's value lives in React state; React is the single source of truth.

```tsx
export function SearchBox({ onSearch }: { onSearch: (term: string) => void }) {
  const [term, setTerm] = useState('');

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();                  // stop the browser's full-page form post
    onSearch(term.trim());
  }

  return (
    <form role="search" onSubmit={handleSubmit}>
      <label htmlFor="search">Search products</label>
      <input
        id="search"
        type="search"
        value={term}                                          // state → input
        onChange={event => setTerm(event.target.value)}       // input → state
        placeholder="Mouse, keyboard..."
      />
      <button type="submit">Search</button>
    </form>
  );
}
```

- `htmlFor`, not `for` (reserved word). Always pair inputs with labels: accessibility, and
  Thursday's tests find inputs **by label** (`getByLabelText('Search products')`).
- Event types: `React.ChangeEvent<HTMLInputElement>`, `React.FormEvent<HTMLFormElement>`,
  `React.MouseEvent<HTMLButtonElement>`. When written inline (`onChange={e => ...}`) TypeScript infers them.
- Numbers from inputs arrive as **strings**: `Number(event.target.value)` (or `valueAsNumber`).

---

## 8. TypeScript essentials you'll use daily

| TypeScript | C# equivalent | Note |
|---|---|---|
| `string`, `number`, `boolean` | `string`, `int/decimal/double`, `bool` | One `number` type for all numbers |
| `string \| null` | `string?` | `strict` mode forces null checks, like nullable reference types |
| `'A' \| 'B'` | `enum` | Just strings at runtime |
| `type X = { id: string; price: number }` | `record X(string Id, decimal Price)` | Structural: any object with that shape fits |
| `T[]` / `ReadonlyArray<T>` | `List<T>` / `IReadOnlyList<T>` | |
| `Promise<T>` | `Task<T>` | `async`/`await` work the same way |
| `x?.name ?? 'n/a'` | `x?.Name ?? "n/a"` | Identical |
| `as Product` | cast | Avoid; it lies to the compiler |
| `any` | `dynamic` | **Avoid.** Use `unknown` and narrow |

**Structural typing** is the big difference: TypeScript checks the *shape*, not the declared name.
Any object with `{ id, name, price }` is a valid `Product`, whether or not it was "declared" as one.

**Money:** JSON numbers become JavaScript `number` (floating point). For display and simple
totals in the cart that's fine; the **server** recalculates the real total with `decimal`
(US-08: the client never decides the price). That's one more reason the API ignores client prices.

---

## 9. Vite and the project layout (T2.03)

**Vite** is the dev server + build tool: instant start, hot reload on save, and a production
build into `dist/`. It replaces Create React App (which the plan says to skip: it's deprecated).

```
frontend/shop-web/
  index.html                 the single HTML page; <div id="root"> is where React renders
  vite.config.ts             dev server port, proxy /api → http://localhost:5080
  tsconfig*.json             TypeScript settings ("strict": true)
  package.json               dependencies + scripts (npm run dev / build / test / lint)
  src/
    main.tsx                 entry: createRoot(document.getElementById('root')).render(<App />)
    App.tsx                  top component: layout + (Tuesday) routes
    components/              shared UI: Layout, Money, Spinner, ErrorMessage, Pager
    features/products/       ProductListPage, ProductCard, StockBadge
    api/types.ts             TypeScript types matching the API JSON (replaced by generated ones Wednesday)
```

**Why a dev proxy?** The UI runs on `http://localhost:5173`, the API on `http://localhost:5080`.
A browser blocks cross-origin calls unless the API sends CORS headers. The Vite proxy forwards
`/api/*` from 5173 to 5080, so the browser sees **one origin** and no CORS setup is needed in
development. (Production: same idea with a reverse proxy, or YARP in Week 3.)

```ts
// vite.config.ts
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5080' },
  },
});
```

**React 18 vs 19:** `npm create vite@latest` now installs React 19. The plan and JD say
**React 18**, so we pin it right after scaffolding (see the build steps). Everything in this note
works the same in both.

---

## 10. Today's build (T2.03–T2.06), step by step

| # | Task | Done when |
|---|---|---|
| T2.03 | Scaffold `frontend/shop-web` with Vite (react-ts), pin React 18, ESLint + Prettier, strict TS | `npm run dev` shows the starter page |
| T2.04 | Layout: header (ShopLite logo, search box, cart badge placeholder), main area | Header on every page |
| T2.05 | Product list page: `fetch('/api/products')` in an effect, `LoadState` union, `ProductCard` with INR price + stock badge | 20 products appear from your API, with "Only 3 left" / "Out of stock" badges |
| T2.06 | Vite proxy `/api` → `http://localhost:5080` | No CORS error; Network tab shows `/api/products` 200 |

Scaffold commands (Monday morning, from the repo root):
```powershell
cd frontend
npm create vite@latest shop-web -- --template react-ts
cd shop-web
npm install
npm install react@18 react-dom@18
npm install -D @types/react@18 @types/react-dom@18
npm run dev
```
Then I'll write the layout, types, `Money`, `StockBadge`, `ProductCard` and `ProductListPage`
into the generated project, the same way as last week.

---

## 11. Self-check

1. What's the difference between props and state?
2. Why does `items.push(newItem); setItems(items);` not re-render?
3. When should you use `setCount(c => c + 1)` instead of `setCount(count + 1)`?
4. Your search effect has no cleanup. What bug can a fast typist hit?
5. Why do you see two `/api/products` requests in development?
6. Why is `key={index}` a bug for a sortable product list?
7. Give two cases where `useEffect` is the wrong tool.
8. What does the Vite proxy solve, and why don't we need CORS in development?
9. Why model loading/error/data as a discriminated union instead of three booleans?
10. JavaScript numbers are floating point. Why is that acceptable for ShopLite's cart?

<details><summary>Answers</summary>

1. Props are inputs from the parent (read-only); state is the component's own data that changes over time and triggers re-renders.
2. It mutates the same array; React compares by reference, sees the same array, and skips the re-render. Create a new array: `setItems([...items, newItem])`.
3. When the new value depends on the previous one (especially with several updates in one event); the updater always receives the latest value.
4. Responses can arrive out of order: an older, slower response overwrites the newer results. Abort the previous request in the cleanup.
5. React 18 StrictMode mounts, unmounts and re-mounts components in development to reveal missing effect cleanups.
6. After sorting, React matches items by position, so component state (and DOM) attaches to the wrong product.
7. Deriving a value from state/props (compute during render) and responding to a user action (do it in the event handler). Also: server data across the app (use RTK Query).
8. The browser blocks cross-origin requests; the proxy makes UI and API look like one origin (5173), so no CORS headers are needed.
9. It makes impossible states unrepresentable, and TypeScript narrows the type per case so you can only read `data` when it exists.
10. The client only displays indicative totals; the server recalculates the real order total with `decimal` and never trusts client prices.
</details>

## Resources (from the plan)
- React: Learn: https://react.dev/learn
- React with TypeScript: https://react.dev/learn/typescript
- Vite guide: https://vite.dev/guide/
