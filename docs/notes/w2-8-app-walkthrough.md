# 8. Walk through the app

> **Time:** 60 minutes. **Goal:** open any file, know what it is for, and follow a click from the button to the database.

Read this with the code open.

## 8.1 The map

```
frontend/shop-web
  index.html            the one HTML page
  package.json          packages and commands
  vite.config.ts        development server, proxy, tests
  public/               files sent as they are: photos, favicon
  src/
    main.tsx            the start, like Program.cs
    App.tsx             all routes
    app/                store.ts (Redux store), hooks.ts (typed hooks)
    api/                calls to the .NET API
    components/         parts used in several places: Layout, Money, Icon, Pager, Spinner...
    features/
      products/         list, card, filters, detail, form
      cart/             rules, saving, cart page, buttons
      orders/           checkout, confirmation, my orders, order detail
    styles/             CSS
    test/               help for the tests
```

Like your API, the code is grouped by **feature**, not by kind. Everything about the cart is in one folder.

**Start:** `main.tsx` creates the store with the saved cart, then draws `<App />` inside three wrappers:

| Wrapper | Gives the whole app |
|---|---|
| `StrictMode` | Extra checks in development |
| `Provider` | The Redux store |
| `BrowserRouter` | The URL |

## 8.2 The component tree of the product list

```
App
└─ Layout
   ├─ SearchBox
   ├─ CartBadge                      reads the store
   └─ ProductListPage                reads the URL
      ├─ ProductFilters              changes the URL
      └─ ProductResults              loads from the API
         ├─ ProductCard  (× 20)
         │  ├─ ProductImage
         │  ├─ StockBadge
         │  ├─ Money
         │  └─ AddToCartButton       changes the store
         └─ Pager                    changes the URL
```

## 8.3 Journey 1: searching for "mouse"

| # | What | Where |
|---|---|---|
| 1 | You type. The box shows each letter; a timer starts again each time | `SearchBox.tsx`, `handleChange` |
| 2 | 300 ms without a key: the URL becomes `/?search=mouse` | `search`, `navigate` |
| 3 | `ProductListPage` reads the URL and renders again | `useSearchParams` |
| 4 | The URL becomes API arguments | `filterParams.ts`, `toProductsQuery` |
| 5 | RTK Query has no such entry in its cache, so it sends `GET /api/products?Search=mouse` | `useGetProductsQuery` |
| 6 | Vite passes it on from port 5173 to 5080 | `vite.config.ts` |
| 7 | **Your code:** the endpoint filters, sorts and returns a page of DTOs | `ProductEndpoints.cs` |
| 8 | The old list was dimmed; now React shows the new cards | `ProductResults` |

## 8.4 Journey 2: adding to the cart

| # | What | Where |
|---|---|---|
| 1 | Click. The button sends `itemAdded(product)` to the store | `AddToCartButton.tsx` |
| 2 | The reducer adds the item, or raises its quantity up to the stock | `cartSlice.ts` |
| 3 | The header and the button read the new state and render again | `CartBadge.tsx`, `AddToCartButton.tsx` |
| 4 | The cart is saved in localStorage | `main.tsx`, `cartStorage.ts` |

**No request to the API.** The cart exists only in this browser.

## 8.5 Journey 3: ordering, when someone was faster

| # | What | Where |
|---|---|---|
| 1 | Click on "Place order". The button is disabled while waiting, so a double click can't order twice | `CheckoutPage.tsx` |
| 2 | `POST /api/orders` with product ids and quantities only | `handlePlaceOrder` |
| 3 | **Your code:** the atomic `UPDATE ... WHERE stock_quantity >= qty` finds too little stock → 409 with `shortages` | `StockService.cs` |
| 4 | `getShortages(error)` reads them from the answer | `orderProblems.ts` |
| 5 | The page names each product and what is left | `OrderProblem` |
| 6 | The cart learns the real stock (`stockUpdated`). The cart page then shows "Only 2 available" | `cartSlice.ts` |
| 7 | You press − and order again → 201 | |
| 8 | The cart is cleared, and `<Navigate>` opens the confirmation | `CheckoutPage.tsx` |
| 9 | `Orders` and `Products` are out of date, so lists load again when shown | `shopApi.ts` |

## 8.6 Journey 4: creating a product

| # | What | Where |
|---|---|---|
| 1 | While you type, the form's `onChange` updates the preview | `ProductForm.tsx` |
| 2 | On submit, `FormData` reads all fields; `POST /api/products` | `handleSubmit` |
| 3 | **Your code:** FluentValidation fails → 400 with `errors` per field | `CreateProductRequestValidator.cs` |
| 4 | Each `Field` shows its own message | `Field` |
| 5 | You correct it → 201 → the page goes to `/?sort=newest` | `navigate` |
| 6 | The tag `Products` was invalidated, so the list is loaded again, with the new product first | `shopApi.ts` |

> **Try it.** Do each journey with F12 → **Network** open, and find the steps that send a request.

## 8.7 When something doesn't work

| Look at | To find |
|---|---|
| **Console** (F12) | Red errors, with the file and line |
| **Network** (F12) | Was a request sent? With which data? What came back? |
| The terminal with `npm run dev` | Errors in our code or in the proxy |
| The terminal with the API | Exceptions on the server |
| `console.log(value)` | The value at that moment. Remove it afterwards |

| Problem | First check |
|---|---|
| "The server could not complete the request (HTTP 502)" on every page | Is the API running? With the API off, Vite's proxy answers with 502 (Bad Gateway) |
| The page is blank | Console: usually an exception while rendering |
| A strange "does not provide an export" error after large changes | Stop `npm run dev` and start it again |
| A new API property is missing in TypeScript | `npm run codegen`, with the API running |

**UI or API?** Look in Network. If the answer is wrong, the problem is in the API. If the answer is right and the page is wrong, it is in the UI.

## 8.8 Exercises

Do them in order. They take 10 to 20 minutes each. Afterwards, undo them with `git restore` as described in [Start here](w2-0-start-here.md).

**1. Free delivery (calculated value).** In the cart's order summary, show "Free delivery" if the total is ₹999 or more, and otherwise how much is missing.

<details><summary>Solution</summary>

In `CartPage.tsx`, above the "Go to checkout" link:

```tsx
<p className="hint">
  {total >= 999 ? (
    'Free delivery'
  ) : (
    <>
      Add <Money amount={999 - total} /> for free delivery
    </>
  )}
</p>
```

No state: it is calculated from the total on each render.
</details>

**2. Show and hide (state and props).** On the product page, hide the SKU behind a button "Show SKU".

<details><summary>Solution</summary>

A small component of its own, at the bottom of `ProductDetailPage.tsx`:

```tsx
function SkuToggle({ sku }: { sku: string }) {
  const [isOpen, setIsOpen] = useState(false);

  return (
    <p className="hint">
      {isOpen && <>SKU: {sku} </>}
      <button type="button" className="text-button" onClick={() => setIsOpen(!isOpen)}>
        {isOpen ? 'Hide SKU' : 'Show SKU'}
      </button>
    </p>
  );
}
```

Import `useState` from `react`, and replace the SKU line with `<SkuToggle sku={product.sku} />`.

Why a new component? `ProductDetailPage` returns early while loading. A `useState` below those returns would break the rule of hooks.
</details>

**3. Test it (testing).** Write a test for exercise 1: with a cart total of ₹6,495, the cart page shows "Free delivery".

<details><summary>Solution</summary>

`src/features/cart/CartPage.test.tsx`:

```tsx
import { screen } from '@testing-library/react';
import { expect, it } from 'vitest';
import { App } from '../../App';
import { renderWithProviders } from '../../test/renderWithProviders';
import { mouseInCart } from '../../test/testData';

it('shows free delivery for a large cart', () => {
  renderWithProviders(<App />, { route: '/cart', cartItems: [mouseInCart] });

  expect(screen.getByText('Free delivery')).toBeInTheDocument();
});
```
</details>

## 8.9 Questions a reviewer may ask

| Question | A good short answer |
|---|---|
| What is React? | A library to build pages from components. I describe the page for the current data, and React updates the DOM |
| Props or state? | Props come from the parent and are read-only. State is the component's own memory, and changing it renders again |
| Why TypeScript? | It finds wrong types before running. Our types are generated from the API, so both sides stay in step |
| Why Redux for the cart? | The header, cards, cart page and checkout all need it. The rules are in one file |
| Why aren't products in a slice? | They belong to the server. RTK Query caches them and knows when to load again |
| How does the list refresh after creating a product? | The mutation invalidates the tag `Products` |
| Why are the filters in the URL? | Refresh, Back and shared links work |
| Why don't you search on every key? | Debounce: one request after 300 ms, not one per letter |
| Can a user change the price? | In their browser, yes. It has no effect: we send only ids and quantities |
| Why no CORS setup? | Vite's proxy makes the UI and the API one origin for the browser |
| What does `useEffect` do, and where do you use it? | It works with things outside React. We have one: it cancels a waiting search |
| How do you test it? | As a user would: find by role and name, click, check the page. Only the server is replaced |
| What would you improve? | Sign-in, editing products, an idempotency key for orders |

If you don't know something, say what you do know and where you would look. That is a better answer than a guess.

## Learn more

- React, "Quick Start" and "Thinking in React": https://react.dev/learn
- JavaScript, explained from the start: https://javascript.info
- TypeScript for Java and C# programmers: https://www.typescriptlang.org/docs/handbook/typescript-in-5-minutes-oop.html
- React Router: https://reactrouter.com/
- Redux Toolkit quick start: https://redux-toolkit.js.org/tutorials/quick-start
- RTK Query overview: https://redux-toolkit.js.org/rtk-query/overview
- Testing Library: https://testing-library.com/docs/react-testing-library/intro/
- HTML and CSS reference: https://developer.mozilla.org/
