# Week 2 · Wed · T2.12: Redux Toolkit + RTK Query

> Time box: **1.5 hours**. Every example points at real code in `frontend/shop-web/src`.
> Skip for now: legacy Redux (`switch` reducers, `connect`) and sagas.

## 1. Two kinds of state, two tools

| | Server state | Client state |
|---|---|---|
| Examples | Products, orders | The cart |
| Who owns it | The database; the browser has a copy that can be out of date | This browser |
| Tool | RTK Query (`api/shopApi.ts`) | A slice (`features/cart/cartSlice.ts`) |

**Never copy server data into a slice.** Then you have two copies and must keep them equal yourself. The cart does
keep a product's name, price and stock, but only as a snapshot; the server decides the final price and stock.

Filters are a third kind: they live in the URL (Tuesday's note).

## 2. Redux in one round trip

Clicking "Add to cart":

1. `dispatch(itemAdded(product))`: the component says **what happened**.
2. The reducer in `cartSlice.ts` calculates the new state.
3. `useAppSelector(selectCartCount)` in `CartBadge.tsx` sees a new number, so the header renders again.

| Redux Toolkit | Similar idea in .NET | Our code |
|---|---|---|
| Store | A singleton holding the app's state | `app/store.ts` |
| Action | A MediatR command | `itemAdded(product)` |
| Reducer | The command's handler, but pure: no HTTP, no clock, no random values | `cartSlice.ts` |
| Selector | A read-only calculated property | `selectCartTotal` |
| Middleware | ASP.NET Core middleware | `shopApi.middleware` |

- **Immer:** `item.quantity = 3` looks like a change to the state. Redux Toolkit turns it into a new copy. This only
  works inside `createSlice`.
- **Totals are selectors, not state.** A stored total could disagree with the items.
- **Typed hooks** (`app/hooks.ts`): `useAppSelector` already knows the shape of our state.

## 3. The generated client

```
C# DTOs and endpoints → swagger.json → npm run codegen → shopApi.generated.ts → useGetProductsQuery()
```

Rename a C# property, run `npm run codegen` with the API running, and `npm run build` shows every place to fix.
Never edit the generated file. Our own rules go in `shopApi.ts`.

We made two changes in the API so that the generated code is good:
- `RequiredPropertiesSchemaProcessor`: without it, every property is optional (`name?: string`).
- `WithName("PlaceOrder")` on the FastEndpoints: without it, the hook is called
  `useShopLiteApiOrdersEndpointsPlaceOrderPlaceOrderEndpointMutation`.

## 4. Queries and mutations

| | Query | Mutation |
|---|---|---|
| For | Reading (GET) | Changing (POST, PUT, DELETE) |
| Runs | By itself when the component shows | When you call the function |
| Cached | Yes, per set of arguments | No |
| Example | `const { data, error } = useGetProductsQuery(query)` | `const [placeOrder, { isLoading }] = usePlaceOrderMutation()` |

- Two components asking for the same thing send **one** request.
- Unused results stay in the cache for 60 seconds, so Back is instant.
- **`data` or `currentData`?** While new arguments load, `data` still has the old result and `currentData` is empty.
  The list uses `data` (dimmed old page, no flicker). The detail page uses `currentData`, so it never shows product A
  under product B's URL.

## 5. Tags: how the list refreshes by itself

- A query **provides** a tag: "I show `Products`".
- A mutation **invalidates** a tag: "`Products` changed".
- RTK Query then reloads the queries on screen with that tag, and drops the unused ones.

| Mutation | Invalidates | Why |
|---|---|---|
| `createProduct` | `Products`, `Categories` | New item, and the category's product count |
| `placeOrder` | `Orders`, `Products` | New order, less stock |
| `cancelOrder` | `Orders`, `Products` | New status, stock given back |

The generator only knew the first tag of each row; the second is added in `shopApi.ts`. An error answer such as 409
invalidates too, so stock is also reloaded after "not enough stock".

## 6. Checkout: what can go wrong

| Case | What the UI does |
|---|---|
| 409 not enough stock | Names each product, what you asked for and what is left; updates the stock in the cart |
| 404 product no longer sold | Names the product |
| No answer from the server | Says the order **may** have been placed, and links to My orders |
| Double click | The button is disabled while the request runs |
| Someone changes prices in localStorage | No effect: only `productId` and `quantity` are sent |

The "no answer" case has a better solution for real shops: an **idempotency key**, a unique id sent with the order so the
server can recognise a repeat. We don't have that.

## 7. TanStack Query, the alternative

| RTK Query | TanStack Query |
|---|---|
| `useGetProductsQuery(query)` | `useQuery({ queryKey: ['products', query], queryFn })` |
| `usePlaceOrderMutation()` | `useMutation({ mutationFn })` |
| `invalidatesTags: ['Products']` | `queryClient.invalidateQueries({ queryKey: ['products'] })` |

Choose RTK Query when the app already uses Redux. Choose TanStack Query when it doesn't.

## 8. Self-check

1. Why is the cart in a slice, but products are not?
2. Why may a reducer write `item.quantity = 3`?
3. Why is the cart total not stored in the state?
4. How does a new product appear in the list without a refresh?
5. What is the difference between `data` and `currentData`?
6. Why does checkout not send prices?
7. Why does `loadCart` check what it reads from localStorage?
8. Why do we warn the user when the server gives no answer?

<details><summary>Answers</summary>

1. The browser owns the cart. Products belong to the server; we only cache them.
2. Immer records the change and builds a new copy. The old state is not touched.
3. It is calculated from the items, so it can never disagree with them.
4. `createProduct` invalidates `Products`, so the list is loaded again.
5. `data` keeps the last result while new arguments load; `currentData` is only for the current arguments.
6. The user can change anything in the browser. The server reads the prices itself.
7. The user or an older version of the app may have written something else there.
8. The order may have been saved before the connection broke, so trying again could order twice.
</details>

## Resources

- Redux Toolkit quick start: https://redux-toolkit.js.org/tutorials/quick-start
- RTK Query overview: https://redux-toolkit.js.org/rtk-query/overview
- TanStack Query overview: https://tanstack.com/query/latest/docs/framework/react/overview
