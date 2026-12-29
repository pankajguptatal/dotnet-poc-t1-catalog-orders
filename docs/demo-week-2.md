# Week 2 demo script (10 minutes): Thu 31 Dec 2026

The running app, no slides. Rehearse once with a timer.

## Before the call (5 min, not part of the 10)

```powershell
docker compose up -d postgres
dotnet run --project src/ShopLite.Api        # terminal 1
cd frontend/shop-web; npm install; npm run dev   # terminal 2
```

- Open http://localhost:5173 in a normal window (**shopper A**) and in a private window (**shopper B**). The private window
  has its own cart.
- Both carts empty. Search `EL-KB-001`: the keyboard should say **Only 3 left**. If not, cancel old keyboard orders in
  My orders.
- Have a third terminal ready in `frontend/shop-web` for the tests.

## 0:00–1:00 · What is new

"Week 1 was the API. Week 2 is the React shop on top of it, from browsing to a cancelled order."

## 1:00–3:00 · Find a product

1. The list: 2,000+ products, 20 per page.
2. Type `mouse` with the browser's Network tab open: **one** request, not five.
3. Choose a category and "Price: high to low". Point at the URL, then refresh: the filters stay.
4. Open a product, press Back: the list is there at once, from the cache.

## 3:00–6:30 · Order it, including the hard case

1. Shopper A: add any mouse that is in stock. The badge changes.
2. Shopper A: search `EL-KB-001`, open it, and add it **3 times**. The button then says "All 3 in cart".
3. Shopper A: open the cart and refresh. The cart is still there.
4. Shopper B: add **1** keyboard, check out, place the order. Confirmation with an order number.
5. Shopper A: check out and place the order → **"Mechanical Keyboard: you asked for 3, 2 available"**. Nothing was ordered.
6. Shopper A: "Change your cart" → press **−** once → place the order. The cart is now empty.
7. My orders: the new order is first. Open it, cancel it: the status changes and the button goes.

There is no sign-in yet, so both windows see the same orders. That comes in Week 3.

## 6:30–8:00 · Add a product

1. New product with SKU `a` and price `0`: the **server's** messages appear next to the fields.
2. SKU `EL-KB-001` with valid values: "already used by another product".
3. SKU `DEMO-001`: the product is first in the list, without a page refresh. Use a new SKU for each rehearsal.

## 8:00–8:45 · Tests

```powershell
npm test
```

"20 tests. They use the page as a person would. Only the server is replaced."

## 8:45–10:00 · Design choices (pick 2)

| Question | Short answer |
|---|---|
| How does the list refresh by itself? | Creating a product invalidates the `Products` tag, so RTK Query loads the list again |
| Why is only the cart in a slice? | The browser owns the cart. Products belong to the server; we only cache them |
| Can a user change prices in the browser? | It has no effect: only product id and quantity are sent |
| How do UI and API stay in step? | `npm run codegen` generates the client from Swagger; a changed field breaks the build |
| Where do the photos come from? | Free-licence photos stored in the project; credits are linked at the bottom of every page. No photo: the category's icon |
| Why no CSS framework? | A few small CSS files with shared variables: change `--accent` and the whole shop changes colour |
| Why not React 19 or React Router 8? | The training stack says React 18, and Router 8 needs React 19 |

## Be upfront about

- No product editing: its API moved to Week 3 (T1.20).
- No sign-in: anyone can add products until Week 3.
- If the server doesn't answer at checkout, the order may still exist. We send the user to My orders; an idempotency key
  would be the full solution.

## Afterwards

Cancel the open demo orders in My orders to give the stock back.
