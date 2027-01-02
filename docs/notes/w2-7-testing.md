# 7. Testing

> **Time:** 30 minutes. **Goal:** read a front-end test and explain what it proves.

## 7.1 The idea

You know unit tests from MSTest. Front-end tests differ in one way: we test **what the user sees and does**, not what is inside a component.

> Good: "When I click *Add to cart*, the header shows *Cart (1)*."
> Bad: "The state variable `count` is 1."

The first test still works after you rewrite the component. The second one breaks, although the shop works.

## 7.2 The tools

| Tool | Job | .NET equivalent |
|---|---|---|
| **Vitest** | Runs the tests, `expect(...)` | MSTest, `Assert` |
| **jsdom** | A simple pretend browser, so tests run without a real one | none |
| **React Testing Library** | Shows a component and finds things on the page | none |
| **user-event** | Clicks and types like a person | none |
| **MSW** | A pretend API: catches requests and answers them | A fake `HttpMessageHandler`, WireMock |

```powershell
npm test              # run once
npm run test:watch    # run again at every save
```

The tests need no API and no database.

## 7.3 One test, line by line

From `ProductListPage.test.tsx`:

```tsx
it('updates the cart badge when a product is added', async () => {                 // 1
  const { user } = renderWithProviders(<App />);                                   // 2
  expect(screen.getByRole('link', { name: 'Cart (0)' })).toBeInTheDocument();      // 3

  await user.click(await screen.findByRole('button', { name: /add to cart.*wireless mouse/i })); // 4

  expect(screen.getByRole('link', { name: 'Cart (1)' })).toBeInTheDocument();      // 5
});
```

1. `it` is a test method, with a sentence as its name.
2. Arrange: show the whole app, with a new empty store.
3. The header says `Cart (0)`.
4. Act: wait until the button of the mouse appears, then click it. The products come from the pretend API. `/.../i` is a regular expression that ignores upper and lower case.
5. Assert: the header now says `Cart (1)`.

One short test proves that loading, the card, the store and the header work together.

## 7.4 Finding things

| Function | Use when |
|---|---|
| `getBy...` | It must be there **now**. Fails at once if not |
| `findBy...` | It will appear **later**, for example after a request. Waits up to 1 second. Needs `await` |
| `queryBy...` | You want to check that it is **not** there. Gives `null` |

We search by **role and name**: "the button called *Place order*". Screen readers find things in the same way. If a test can't find your button, a blind person can't either.

## 7.5 The pretend API

`test/server.ts` has the normal answers. A test can replace one, here with your API's 409:

```tsx
server.use(
  http.post('*/api/orders', () =>
    HttpResponse.json(
      { status: 409, code: 'insufficient_stock', shortages: [{ productId: mouse.id, requested: 5, available: 3 }] },
      { status: 409 },
    ),
  ),
);
```

Why not replace `usePlaceOrderMutation` with a fake? Because then our own request and error code would not run, and that is where mistakes hide.

A request that no handler expects gets an error, so a test can never reach a real API by accident.

## 7.6 Our tests

| File | Proves |
|---|---|
| `ProductListPage.test.tsx` | Products appear; the badge changes; out of stock is disabled; an API failure shows a message |
| `SearchBox.test.tsx` | Typing "mouse" sends one search, not five |
| `CheckoutPage.test.tsx` | A 409 names the product; a good order clears the cart and sends no prices |
| `ProductForm.test.tsx` | A server error appears at its field |
| `ProductImage.test.tsx` | A missing or broken photo shows the icon |
| `cartSlice.test.ts` | The cart's limits, and saving. Plain functions, so no page is needed |

Each test starts clean: a new store, an empty localStorage, the normal answers. See `setupTests.ts` and `renderWithProviders.tsx`.

**What these tests don't prove:** that the UI and the real API fit together. The generated types help with that, and we try the full flow in a real browser.

> **Try it.** A test is only useful if it can fail. In `SearchBox.tsx`, set `DEBOUNCE_MS` to `0` and run `npm test`. One test fails. Put it back.

## 7.7 Version note

We use MSW 3. Many examples online are for version 2, which imports `http` from `msw`; now it is `msw/http`.

## Check yourself

1. What do we test: what is inside a component, or what the user sees? Why?
2. What is the difference between `getBy` and `findBy`?
3. What does MSW replace, and what runs for real?
4. Why does each test get its own store?
5. Why do we search by role and name?

<details><summary>Answers</summary>

1. What the user sees. Such a test survives a rewrite of the component.
2. `getBy` needs it now; `findBy` waits for it.
3. Only the server. Our components, the store and the request code are real.
4. So the cart and cache of one test can't affect the next.
5. That's how users and screen readers find things.
</details>

**Next:** [Walk through the app](w2-8-app-walkthrough.md)
