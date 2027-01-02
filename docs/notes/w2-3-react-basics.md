# 3. React basics

> **Time:** 90 minutes. This is the most important note. **Goal:** explain components, props, state and rendering in your own words.

## 3.1 The idea

> **The page is a function of the data.** Give the same data, get the same page.

You write functions that say what the page looks like for the current data. When the data changes, React runs those functions
again, compares the result with last time, and changes only the differences in the DOM.

## 3.2 Set up a playground

Make a page for experiments. Create `src/Playground.tsx`:

```tsx
export function Playground() {
  return <h1>Hello, React</h1>;
}
```

In `src/App.tsx`, add an import at the top, and a route next to the others:

```tsx
import { Playground } from './Playground';
```
```tsx
<Route path="play" element={<Playground />} />
```

Open http://localhost:5173/play. Each time you save, the page updates by itself. When you are done, delete the file and the two lines.

## 3.3 Components and JSX

A **component** is a function that returns a piece of the page. Its name starts with a **capital letter**. The HTML-like code is
**JSX**. You use a component like your own HTML tag:

```tsx
function Greeting() {
  return <p>Welcome to ShopLite</p>;
}

export function Playground() {
  return (
    <div>
      <Greeting />
      <Greeting />
    </div>
  );
}
```

JSX is not HTML, but a short way to write function calls that make objects. The differences you need:

| Rule | Example |
|---|---|
| `{ }` puts a JavaScript expression in the page | `<p>{product.name}</p>` |
| Text in quotes, everything else in `{ }` | `<Icon name="cart" size={48} />` |
| `className`, not `class` | `<p className="hint">` |
| `htmlFor`, not `for` | `<label htmlFor="sku">` |
| Close every tag | `<input />`, `<Icon />` |
| Return **one** outer element. `<>...</>` groups without adding an element | see `CartPage.tsx` |
| Comments | `{/* like this */}` |

JSX also makes your text safe: a product named `<script>...` is shown as text and never runs. This stops a common attack
(cross-site scripting, XSS).

**Showing things conditionally.** Inside `{ }` you can't write `if`, because it isn't an expression. Use one of these:

```tsx
if (items.length === 0) {
  return <p>Your cart is empty</p>;             // 1. return early
}

{isShort && <p>Only {maxQuantity} available</p>}   // 2. show it or show nothing
{isLoading ? 'Saving...' : 'Create product'}       // 3. one or the other
```

## 3.4 Props: the input of a component

```tsx
export function Money({ amount }: { amount: number }) {
  return <span className="money">{inrFormatter.format(amount)}</span>;
}

<Money amount={799} />   // shows ₹799.00
```

React collects the attributes in one object, the **props**. We take `amount` out of it (note 2, destructuring).

- **Props are read-only.** A component never changes its input.
- **Data flows down:** a parent gives data to its children. `ProductListPage` → `ProductCard` → `Money`.
- **Events flow up:** a parent can pass a function, and the child calls it. `<button onClick={...}>` works like this.
- **`children`** is a special prop: what you put between the tags. `EmptyMessage` shows whatever you put in it.

Forget a prop or use the wrong type, and TypeScript marks it at once.

**Why small components?** Money is formatted in one place. If the format changes, you change one file.

## 3.5 State: what a component remembers

Local variables are lost when a function ends. To remember something between renders, use **state**:

```tsx
import { useState } from 'react';

export function Playground() {
  const [count, setCount] = useState(0);

  return (
    <button type="button" onClick={() => setCount(count + 1)}>
      Clicked {count} times
    </button>
  );
}
```

`useState(0)` returns two things: the current value, and a function to change it. The `0` is only used the first time.

What happens on a click:

```
click → setCount(1) → React runs Playground() again → useState now gives 1
      → the new JSX says "Clicked 1 times" → React changes that text in the DOM
```

This cycle is React. Each run of the function is called a **render**.

> **Try it.** Replace the state with a normal variable: `let count = 0;` and `onClick={() => { count = count + 1; }}`.
> Nothing happens on screen. The variable changes, but React doesn't know and doesn't render. That is why state exists.

### Four rules of state

**1. The value doesn't change during a render.** `setCount` asks for a **new** render; it doesn't change `count` now.

```tsx
setCount(count + 1);
console.log(count); // still the old value
```

If you calculate from the previous value several times in one event, pass a function: `setCount((c) => c + 1)`.

**2. Never change an object or array in state. Make a new one.** React only checks whether it is **the same object**, like
`ReferenceEquals`. If it is, React thinks nothing changed.

```tsx
items.push(newItem); setItems(items);     // wrong: same array, no render
setItems([...items, newItem]);            // right: a new array
```

**3. Don't store what you can calculate.** Two copies can disagree.

```tsx
const isShort = item.quantity > maxQuantity; // right: calculated on every render (CartPage.tsx)
```

**4. State belongs to one component on one place on the page.** Two `<Playground />` have two separate counters. If two components need
the same value, move it to a shared parent, or to a store (note 5).

### Where does state live in ShopLite?

| Data | Place | Why |
|---|---|---|
| Text being typed in the search box | `useState` in `SearchBox` | Nobody else needs it |
| Search, category, sort, page | The URL | Refresh, Back and sharing work (note 4) |
| Cart | Redux store | Many components need it (note 5) |
| Products, orders | RTK Query's cache | They belong to the server (note 5) |

## 3.6 Rendering, and why it is fast

A render does **not** redraw the page. It only runs your functions and gives React a new description. React compares it with
the previous one and changes only the differences in the DOM. You may hear "virtual DOM" (the description) and "reconciliation"
(the comparison).

A component renders when:
1. its state changes,
2. its parent renders,
3. something it reads through a hook changes, such as the store or the URL.

So a component can run many times. **Rendering must have no side effects:** no API calls and no changes to things outside. Those belong in
event handlers and effects.

In development, `<StrictMode>` in `main.tsx` runs components twice on purpose, to reveal such mistakes. That's why a `console.log`
appears twice.

## 3.7 Events

```tsx
<button type="button" onClick={handleCancel}>Cancel order</button>
```

You pass a function; React calls it on the event. Common ones are `onClick`, `onChange` and `onSubmit`.

- Write `onClick={handleCancel}`, not `onClick={handleCancel()}`.
- Always give `type="button"`. In a form, a button without a type submits the form.

## 3.8 Lists and keys

Turn data into elements with `map`:

```tsx
<ul>
  {items.map((item) => (
    <li key={item.productId}>{item.name}</li>
  ))}
</ul>
```

**`key` is the primary key of a list item.** With it, React knows which item moved, was added or was removed.

Use the id from your data, not the position in the array. If you remove the first item, every position shifts, and React would connect
remembered state, such as typed text, to the wrong item.

## 3.9 Forms

By default the browser sends a form itself and loads a new page. We stop that and do it in JavaScript:

```tsx
function handleSubmit(event: FormEvent<HTMLFormElement>) {
  event.preventDefault();
  // ...send with our own code
}
```

There are two ways to handle inputs, and ShopLite uses both:

| | Controlled | Uncontrolled |
|---|---|---|
| Who holds the text | React state | The input itself |
| Code | `value={term} onChange={...}` | Read all fields with `FormData` |
| Use when | You need the value while typing | You need it only at the end |
| In ShopLite | `SearchBox.tsx` | `ProductForm.tsx` |

A controlled input is a circle: key press → `onChange` → `setTerm` → render → the input shows `term`. If you give `value` without
`onChange`, you can't type in it.

`ProductForm` has seven fields. With `FormData` it doesn't need a `useState` for each.

**Validation:** the browser checks only that required fields are filled in (`required`). All other rules stay in your FluentValidation
class. The API returns `errors: { sku: [...] }`, and the form shows each message next to its field. So each rule exists once.

## 3.10 Hooks

Functions that start with `use` are **hooks**. They connect a component to React's features.

| Hook | Gives you | Note |
|---|---|---|
| `useState` | A remembered value | 3 |
| `useEffect` | Code that works with something outside React | 3 |
| `useRef` | A remembered value that doesn't cause a render | 3 |
| `useParams`, `useSearchParams`, `useNavigate` | The URL | 4 |
| `useAppSelector`, `useAppDispatch` | The store | 5 |
| `useGetProductsQuery` and others | Data from the API | 5 |

**The rule:** call hooks at the top of the component, never inside an `if`, a loop, or after an early `return`. React recognises
hooks only by their **order**. If one is skipped, all later ones get the wrong value. ESLint warns you.

## 3.11 Effects

Some work is not about drawing the page, but about something **outside** React: a timer, a browser feature, a connection. That is what
`useEffect` is for. It runs **after** React has updated the page.

```tsx
useEffect(() => {
  const timer = window.setInterval(() => console.log('tick'), 1000); // start
  return () => window.clearInterval(timer);                          // clean up
}, []);                                                              // when to run again
```

**The array at the end** says when it runs again:

| Array | Runs |
|---|---|
| `[]` | Once, after the component appears |
| `[id]` | At the start, and each time `id` changes |
| no array | After every render. Almost always a mistake |

**The returned function** cleans up, like `Dispose()`. It runs before the effect runs again, and when the component disappears.

**Most components need no effect.** ShopLite has only one, in `SearchBox`: it cancels a waiting search when you open another page.

| You want to | Don't use an effect. Instead |
|---|---|
| Calculate a value from state or props | Calculate it while rendering |
| React to a click | Do it in the click handler |
| Load data | Use RTK Query |

### `useRef`

`useRef` remembers a value **without** causing a render. `SearchBox` keeps its timer's id in `timer.current`. The page doesn't show that id, so
changing it needs no render.

## 3.12 One component, line by line

`src/features/cart/CartPage.tsx`, the row for one product, made a little shorter:

```tsx
function CartLine({ item }: { item: CartItem }) {                  // 1
  const dispatch = useAppDispatch();                                // 2
  const maxQuantity = getMaxQuantity(item.stockQuantity);
  const isShort = item.quantity > maxQuantity;                      // 3

  return (
    <li className="line">
      <Link to={`/products/${item.productId}`}>{item.name}</Link>
      {isShort && <p className="field-error">Only {maxQuantity} available</p>}   {/* 4 */}
      <Money amount={item.unitPrice * item.quantity} />             {/* 5 */}
      <button type="button" onClick={() => dispatch(itemRemoved(item.productId))}> {/* 6 */}
        Remove
      </button>
    </li>
  );
}
```

1. A component with one prop, `item`.
2. A hook, at the top.
3. A calculated value, not state.
4. Shown only when the stock is too low.
5. Another component, with a calculated prop.
6. A function that runs on the click. It tells the store what happened (note 5).

## 3.13 Mistakes everyone makes

| You see | Likely cause |
|---|---|
| Nothing changes after a click | You changed a variable or an array, not the state |
| "Too many re-renders" | You call a set function while rendering: `onClick={setCount(1)}` |
| "Each child in a list should have a unique key" | `key` is missing after `map` |
| A lone "0" on the page | `{count && ...}`. Write `{count > 0 && ...}` |
| "Rendered fewer hooks than expected" | A hook stands after an early `return` or in an `if` |
| The page reloads when you submit a form | `event.preventDefault()` is missing |
| "Objects are not valid as a React child" | You put an object in `{ }`. Show one of its properties |

## 3.14 Practise

In your playground, build these without copying:

1. A component `<Hello name="Asha" />` that shows "Hello, Asha".
2. A quantity picker with − and + that stays between 1 and 5.
3. A text box and a button that adds the text to a list. Empty text is not added.

<details><summary>One possible solution for 2 and 3</summary>

```tsx
import { useState, type FormEvent } from 'react';

export function Playground() {
  const [quantity, setQuantity] = useState(1);
  const [names, setNames] = useState<string[]>([]);
  const [text, setText] = useState('');

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (text.trim() === '') {
      return;
    }
    setNames([...names, text.trim()]); // a new array
    setText('');
  }

  return (
    <>
      <button type="button" disabled={quantity === 1} onClick={() => setQuantity(quantity - 1)}>
        −
      </button>
      <span>{quantity}</span>
      <button type="button" disabled={quantity === 5} onClick={() => setQuantity(quantity + 1)}>
        +
      </button>

      <form onSubmit={handleSubmit}>
        <label htmlFor="name">Name</label>
        <input id="name" value={text} onChange={(event) => setText(event.target.value)} />
        <button type="submit">Add</button>
      </form>
      <ul>
        {/* We only add at the end and have no ids, so the position is good enough here. */}
        {names.map((name, index) => (
          <li key={index}>{name}</li>
        ))}
      </ul>
    </>
  );
}
```
</details>

## Check yourself

1. What is a component? What are props?
2. What is the difference between props and state?
3. What happens, step by step, after `setCount(1)`?
4. Why does `items.push(x); setItems(items)` not update the page?
5. What is `key` for, and why not use the position?
6. What is a controlled input?
7. Name two situations where you should not use `useEffect`.
8. Why may a hook not stand inside an `if`?
9. Does a render redraw the whole page?

<details><summary>Answers</summary>

1. A function that returns a piece of the page. Props are its input.
2. Props come from the parent and are read-only. State belongs to the component and changes over time.
3. React runs the component again, `useState` gives the new value, React compares the new JSX with the old one and changes the difference.
4. It is still the same array object, so React sees no change.
5. It tells React which item is which. Positions shift when you remove or sort items.
6. An input whose text comes from React state, with `value` and `onChange`.
7. To calculate a value, and to react to a click. (Also: to load data, when you have RTK Query.)
8. React recognises hooks by their order. Skipping one mixes them up.
9. No. It runs the functions; React then changes only what is different.
</details>

**Next:** [Pages and URLs](w2-4-pages-and-urls.md)
