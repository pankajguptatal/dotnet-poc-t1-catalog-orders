# Week 2 · Thu · T2.18: Front-end tests with Vitest, RTL and MSW

> Time box: **30 minutes**. Every example points at real code in `frontend/shop-web/src`.
> Skip for now: snapshot tests, Enzyme, Cypress.

## 1. Who does what

| Tool | Job | Similar in .NET |
|---|---|---|
| **Vitest** | Finds and runs the tests, `expect(...)` | MSTest |
| **jsdom** | A simulated browser inside Node | none |
| **React Testing Library (RTL)** | Renders components and finds things on the page | none |
| **user-event** | Types and clicks like a person | none |
| **MSW** | Answers HTTP requests with made-up responses | WireMock, or a fake `HttpMessageHandler` |

`npm test` runs everything once. `npm run test:watch` runs again on every save.

## 2. Test what the user sees

Our tests render the whole `<App />` and use it as a person would. They never look at component state or CSS classes, so
we can rewrite the inside of a component without touching its tests.

**Find elements by role and name**, as a screen reader does:

```tsx
screen.getByRole('button', { name: 'Place order' });
screen.getByLabelText('SKU');
```

If a test can't find a button this way, a blind user can't either.

| Query | Use when | If missing |
|---|---|---|
| `getBy...` | It must be there now | Fails at once |
| `findBy...` | It appears later, such as after a request | Waits up to 1 second, then fails |
| `queryBy...` | You want to check it is **not** there | Returns `null` |

## 3. Why MSW and not a mocked hook?

We could replace `useGetProductsQuery` with a fake. Then the test would skip RTK Query, the URL and the error handling,
which is where mistakes hide. MSW answers at the network level, so all of our own code runs.

- `test/server.ts` has the default, successful answers.
- One test can change an answer with `server.use(...)`, such as the 409 in `CheckoutPage.test.tsx`.
- `onUnhandledFrame: 'error'`: a request nobody planned for gets an error, never the real API.

We use **MSW 3**. Most examples online are for version 2: they import `http` from `msw` (now `msw/http`) and use
`onUnhandledRequest` (now `onUnhandledFrame`).

## 4. Each test starts clean

`renderWithProviders` creates a **new store** for each test, and `setupTests.ts` clears localStorage and the MSW changes.
Otherwise one test's cart or cached products would show up in the next. That is why `store.ts` exports a
`createStore()` function and not one shared store.

## 5. Our tests

| File | What it proves |
|---|---|
| `ProductListPage.test.tsx` | Products show; adding updates the badge; out of stock is disabled; an API failure shows an error |
| `SearchBox.test.tsx` | Typing "mouse" sends one search, not five |
| `CheckoutPage.test.tsx` | A 409 names the product; success clears the cart and sends no prices |
| `ProductForm.test.tsx` | A server error appears at its field |
| `ProductImage.test.tsx` | No photo, or a broken one, shows the icon |
| `cartSlice.test.ts` | Quantity limits and saving. Plain functions, so no rendering |

**A test is only useful if it can fail.** To check, set `DEBOUNCE_MS` to `0` in `SearchBox.tsx`, run `npm test`, see it
fail, and put it back.

These tests don't prove that the UI and the real API agree. The generated types and the demo flow cover that.

## 6. Self-check

1. What is the difference between `getBy` and `findBy`?
2. Why do we find a button by its role and name, not by its CSS class?
3. What does MSW replace, and what still runs for real?
4. Why does each test get its own store?
5. Why do the `cartSlice` tests need no component?

<details><summary>Answers</summary>

1. `getBy` needs the element now. `findBy` waits for it.
2. That is how users find it, and the test survives a restyle.
3. Only the server. Components, Redux, RTK Query and the request itself are real.
4. So one test's cart and cached data can't affect another.
5. A reducer is a pure function: state and action in, new state out.
</details>

## Resources

- Which query to use: https://testing-library.com/docs/queries/about
- Vitest: https://vitest.dev/guide/
- MSW: https://mswjs.io/docs/
