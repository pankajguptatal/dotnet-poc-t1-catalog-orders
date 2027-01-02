# 5. Server data and the cart

> **Time:** 70 minutes. **Goal:** explain where the cart lives, how products are loaded, and why a new product appears without a refresh.

## 5.1 The problem

The header shows the number of items in the cart. The button on each card changes it. The cart page and the checkout need it too. These components are
far apart on the page.

You could keep the cart in a shared parent and pass it down through every component in between. That is called **prop drilling**, and it gets painful.
Instead we use a **store**: one object outside the components that every component can read.

There are two kinds of shared data, and they need different tools:

| | Client state | Server state |
|---|---|---|
| Example | Cart | Products, orders |
| Who owns it | This browser | The database |
| Can it be out of date? | No | Yes, someone else may order |
| Tool | **Redux Toolkit** slice | **RTK Query** |

Both are in the same package, `@reduxjs/toolkit`.

---

# Part A: the cart (Redux Toolkit)

## 5.2 The words

| Word | Meaning | In ShopLite |
|---|---|---|
| **Store** | The one object with the shared state | `app/store.ts` |
| **Slice** | One part of it, with its rules | `features/cart/cartSlice.ts` |
| **Action** | A small object that says what happened | `itemAdded(product)` |
| **Dispatch** | Send an action to the store | `dispatch(itemAdded(product))` |
| **Reducer** | A function: old state + action → new state | `itemAdded(state, action) { ... }` |
| **Selector** | Reads something from the state | `selectCartCount` |

If you know CQRS: an action is like a command, a reducer is like its handler, a selector is like a query. But a reducer must be **pure**: no API calls, no
current time, no random numbers. Same input, same result.

The state only changes through actions. So all cart rules are in one file, and you can always see what happened.

## 5.3 Following one click

```
1. You click "Add to cart"            AddToCartButton.tsx
2. dispatch(itemAdded(product))       "this happened"
3. The reducer makes the new state    cartSlice.ts
4. The store tells the components     react-redux
5. CartBadge reads the new count      useAppSelector(selectCartCount)
6. React updates "1" in the header
```

The button knows nothing about the header, and the header nothing about the button. They only share the store.

## 5.4 The code

**The rules**, shortened from `cartSlice.ts`:

```ts
const cartSlice = createSlice({
  name: 'cart',
  initialState,                                   // { items: [] }
  reducers: {
    itemRemoved(state, action: PayloadAction<string>) {
      state.items = state.items.filter((item) => item.productId !== action.payload);
    },
  },
  selectors: {
    selectCartCount: (state) => state.items.reduce((sum, item) => sum + item.quantity, 0),
  },
});
```

- `action.payload` is the data sent with the action. Here it is the product's id.
- `createSlice` makes the function `itemRemoved(...)` for you, so you can dispatch it.
- **Didn't we say never to change state?** Yes. But inside `createSlice`, a library called **Immer** watches your changes and builds a new object from
  them. Only there may you write `item.quantity = 3`.
- The total is a selector, not stored. A stored total could be wrong.

**Reading and changing**, from `CartBadge.tsx` and `AddToCartButton.tsx`:

```tsx
const count = useAppSelector(selectCartCount); // renders again only when this value changes
const dispatch = useAppDispatch();
<button type="button" onClick={() => dispatch(itemAdded(product))}>
```

**Connecting it.** In `main.tsx`, `<Provider store={store}>` surrounds the app. It makes the store available to all components, like registering a singleton
in `Program.cs`.

## 5.5 Surviving a refresh

A refresh clears the memory, and the store with it. The browser has a small text storage per site, **localStorage**, that stays.

- On start, `main.tsx` calls `loadCart()` and gives the result to the store.
- After each change of the cart, `store.subscribe(...)` calls `saveCart()`.
- `cartStorage.ts` checks what it reads. The user, or an older version of our app, may have written something else.

> **Try it.** Add a product. Press F12 → **Application** → **Local storage** → `http://localhost:5173`. You see `shoplite.cart`. Change the text to
> `{broken` and refresh: the cart is empty, and the app still works.

---

# Part B: products and orders (RTK Query)

## 5.6 What it does for us

In C# you would write an `HttpClient` call and perhaps a cache. In the browser you also need: "is it loading?", "did it fail?", "do I already have it?", "is it
out of date?". **RTK Query** handles all of that. A component writes one line:

```tsx
const { data, error, isFetching } = useGetProductsQuery(query);
```

| Field | Meaning |
|---|---|
| `data` | The answer, or `undefined` if there is none yet |
| `error` | What went wrong, or `undefined` |
| `isLoading` | Loading for the first time |
| `isFetching` | Loading now, also when old data is already shown |

Every page follows the same three steps. From `ProductDetailPage.tsx`, shortened:

```tsx
const { currentData: product, error } = useGetProductByIdQuery({ id });

if (error) {
  return <ErrorMessage message={getErrorMessage(error)} />;
}
if (!product) {
  return <Spinner />;       // no error and no data: still loading
}
return <h1>{product.name}</h1>; // TypeScript knows that product exists
```

**`data` or `currentData`?** When you go from page 1 to page 2, `data` keeps page 1 until page 2 arrives. The list shows it dimmed, so nothing flickers.
`currentData` is empty in that time. The detail page uses it, because it must never show product A at the address of product B.

## 5.7 Query and mutation

| | Query | Mutation |
|---|---|---|
| Purpose | Read (GET) | Change (POST, PUT, DELETE) |
| Starts | By itself, when the component appears | When you call it |
| Cached | Yes | No |
| Looks like | `const { data } = useGetMyOrdersQuery({})` | `const [placeOrder, { isLoading }] = usePlaceOrderMutation()` |

RTK Query uses the word **mutation** for "a request that changes something on the server".

**The cache.** Each combination of arguments has its own entry. If two components ask for the same thing, one request is sent. An entry that nobody uses
stays for 60 seconds. That's why Back shows the list at once.

## 5.8 Tags: why a new product appears by itself

A cache must know when it is out of date. RTK Query uses **tags**, which are just labels:

- A query **provides** a tag: "my data is about `Products`".
- A mutation **invalidates** a tag: "`Products` has changed".
- RTK Query then loads the affected queries again.

```
Create product → POST succeeds → "Products" is out of date → the list is loaded again → the new product is there
```

| Mutation | Invalidates | Because |
|---|---|---|
| `createProduct` | `Products`, `Categories` | New product; categories show a product count |
| `placeOrder` | `Orders`, `Products` | New order; less stock |
| `cancelOrder` | `Orders`, `Products` | New status; stock is given back |

A failed request does this too. So after "not enough stock", the products are loaded again with their real stock.

You find this in `api/shopApi.ts`. In .NET terms: it is removing entries from `IMemoryCache` after a write, but declared in one place.

## 5.9 We don't write the API calls ourselves

```
C# endpoints and DTOs → swagger.json → npm run codegen → shopApi.generated.ts → useGetProductsQuery()
```

A tool reads your Swagger document and writes the TypeScript types and hooks. If you rename a property in C# and run `npm run codegen`, then `npm run build`
shows every place in the UI that must change. The compiler guards the contract between back end and front end.

| File in `src/api` | Content |
|---|---|
| `emptyApi.ts` | The start: where the API is |
| `shopApi.generated.ts` | Generated. **Never edit it**, the next run overwrites it |
| `shopApi.ts` | Our additions: the tag rules. The app imports hooks from here |
| `errors.ts` | Turns errors into a message for the user |

For this we changed two small things in the API: `RequiredPropertiesSchemaProcessor` marks properties that are never null as required, and `WithName("PlaceOrder")` gives
the order endpoints short names.

## 5.10 Errors: your ProblemDetails in the UI

| The API answers | The UI shows |
|---|---|
| 400 with `errors` | Each message next to its field (`ProductForm`) |
| 404 | "Product not found" |
| 409 `duplicate_sku` | A message at the SKU field |
| 409 `insufficient_stock` | "Mechanical Keyboard: you asked for 3, 2 available" |
| No answer | "Your order may or may not have been placed" with a link to My orders |

The last one matters. If the connection breaks after sending, the order may already be saved, and trying again could order twice. The full solution is an
**idempotency key**: a unique id sent with the order, so the server recognises a repeat. We don't have that yet.

## 5.11 Alternatives you may hear about

| Name | What it is |
|---|---|
| **Context** | Built into React, to give a value to a whole part of the page. Good for things that rarely change, such as a theme |
| **Zustand** | A smaller store |
| **TanStack Query** | Like RTK Query, but without Redux. `invalidateQueries` is the same idea as our tags |

We use Redux Toolkit with RTK Query because the plan asks for it, and because one package covers the cart and the server data.

> **Try it.** Install the browser extension **Redux DevTools**. It lists every action, with the state before and after. Add a product and look for `cart/itemAdded`.

## Check yourself

1. Why is the cart in the store, but the text in the search box not?
2. What are an action, a reducer and a selector?
3. Why may we write `item.quantity = 3` in a slice, but not elsewhere?
4. What is the difference between a query and a mutation?
5. How does a new product appear in the list without a refresh?
6. What do you do in the UI after adding a property to a DTO?
7. Why does the checkout send no prices?
8. Why do we check what we read from localStorage?

<details><summary>Answers</summary>

1. Many components need the cart. Only the search box needs its text.
2. What happened; the function that calculates the new state; a function that reads from the state.
3. Immer turns the change into a new object. It only works inside `createSlice`.
4. A query reads, starts by itself and is cached. A mutation changes something and starts when you call it.
5. `createProduct` invalidates the tag `Products`, so the list is loaded again.
6. Run `npm run codegen` with the API running, then use the property.
7. The user controls the browser and could change them. The server reads the prices itself.
8. The user or an older version of the app may have written something else there.
</details>

**Next:** [Styling](w2-6-styling.md)
