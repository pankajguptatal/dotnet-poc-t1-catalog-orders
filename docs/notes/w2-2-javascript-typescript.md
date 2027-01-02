# 2. JavaScript and TypeScript for C# developers

> **Time:** 50 minutes. **Goal:** read any line of ShopLite's front end without guessing at the syntax.

**JavaScript** is the language browsers run. **TypeScript** is JavaScript plus types. Our tools remove the types before the
code reaches the browser, so types help **you**, not the running program.

> **Try it.** Press F12, open **Console**, and type any example without types, such as `0.1 + 0.2`.

## 2.1 Variables and functions

```ts
const price = 799;        // can't be assigned again. Use this by default
let count = 1;            // can be assigned again
count = 2;
```

`const` fixes the variable, not the object behind it: `const items = []; items.push(1);` works. It is like a `readonly` field.

There are two ways to write a function:

```ts
function add(a: number, b: number): number {
  return a + b;
}

const add = (a: number, b: number) => a + b; // arrow function, like a C# lambda
```

ShopLite uses `function` for components and named helpers, and arrows for short functions that are passed along:

```tsx
onClick={() => dispatch(cartCleared())}
```

Read it as: "here is a function; call it when the button is clicked."

**A classic mistake:** `onClick={dispatch(cartCleared())}` without `() =>` calls the function **now**, while drawing the page,
not on the click.

## 2.2 Text

```ts
`/products/${id}` // backticks + ${ } = C#'s $"/products/{id}"
```

Normal text uses single quotes: `'cart'`. There is no separate `char` type.

## 2.3 Equality, null and "falsy"

| Write | Meaning |
|---|---|
| `===`, `!==` | Equal, not equal. **Always use these** |
| `==` | Converts types first: `'1' == 1` is `true`. Avoid |

JavaScript has two kinds of "nothing":

| Value | Usually means |
|---|---|
| `undefined` | Never set: a missing property or argument |
| `null` | Set to "nothing" on purpose. JSON from our API uses this |

An `if` accepts any value. These count as false ("falsy"): `false`, `0`, `''`, `null`, `undefined`, `NaN`.
Everything else is true, **even an empty array or object**.

| Operator | Uses the right side when the left is | Example |
|---|---|---|
| `??` | `null` or `undefined` | `quantity ?? 0` (same as C#) |
| `\|\|` | any falsy value, also `0` and `''` | `text('description') \|\| null` turns empty text into null |
| `?.` | (stops and gives `undefined`) | `problem?.detail` (same as C#) |

`a && b` gives `b` if `a` is truthy, and otherwise `a`. React code uses it for "show this only if":

```tsx
{count > 0 && <span>{count}</span>}
```

Why not `{count && ...}`? If `count` is `0`, the result is `0`, and React would show a lone "0" on the page.

## 2.4 Numbers

There is one number type for everything: `number`, a `double`.

```ts
0.1 + 0.2         // 0.30000000000000004
Number('12')      // 12
Number('abc')     // NaN, "not a number"
Number('')        // 0, careful!
```

`double` is not safe for money. We accept it because the browser only **shows** totals. The server calculates the real
total with `decimal`.

## 2.5 Objects

```ts
const product = { id: 'p1', name: 'Mouse', price: 799 };
product.name; // 'Mouse'
```

No class needed. Four shortcuts appear everywhere:

```ts
// 1. Short form: same as { productId: productId, quantity: quantity }
const line = { productId, quantity };

// 2. Destructuring: take properties out into variables
const { name, price } = product;

// 3. ... with a default value and a new name
const { data: categories = [] } = result; // take "data", call it "categories", use [] if undefined

// 4. Spread: copy, then change
const cheaper = { ...product, price: 699 }; // like C#'s: product with { Price = 699 }
```

Destructuring also works in parameters. This is how nearly every component starts:

```tsx
function Money({ amount }: { amount: number }) { ... }
//             ^ take "amount" out of the one object we get
//                         ^ the type of that object
```

## 2.6 Arrays: you already know LINQ

| JavaScript | LINQ |
|---|---|
| `items.map(x => x.name)` | `Select(x => x.Name)` |
| `items.filter(x => x.price > 100)` | `Where(...)` |
| `items.find(x => x.id === id)` | `FirstOrDefault(...)`, gives `undefined` |
| `items.some(...)`, `items.every(...)` | `Any(...)`, `All(...)` |
| `items.reduce((sum, x) => sum + x.price, 0)` | `Aggregate(0, (sum, x) => sum + x.Price)` |
| `[...items, newItem]` | `items.Append(newItem).ToList()` |
| `items.length` | `Count` |

Differences: there is no lazy evaluation, so each call makes a new array at once. Array destructuring goes by position:
`const [first, second] = items;`. You'll see it with hooks: `const [term, setTerm] = useState('');`.

## 2.7 async and await

They work as in C#. `Promise<T>` is `Task<T>`.

```ts
async function handlePlaceOrder() {
  const result = await placeOrder(request);
}
```

- JavaScript in a page runs on **one thread**. `await` doesn't block it; the page stays usable.
- A long calculation does block it, and the page freezes. That's why heavy work belongs on the server.
- `void handleSubmit(event)` in our code says: "I start this and don't wait for it, on purpose."

## 2.8 Modules: import and export

Each file is a module. Nothing is visible outside unless you `export` it. There are no namespaces; the file path counts.

```ts
export function Money() { ... }                           // in Money.tsx
import { Money } from '../../components/Money';           // ./ = this folder, ../ = one up
import { useState } from 'react';                         // no dots = an npm package
import type { OrderDto } from '../../api/shopApi.generated'; // only a type
```

## 2.9 TypeScript's types

```ts
type CartItem = {
  productId: string;
  quantity: number;
  imageUrl?: string | null; // ? = may be missing.  | = "or"
};
```

| TypeScript | C# |
|---|---|
| `string`, `number`, `boolean` | `string`, `double`, `bool` |
| `CartItem[]` | `List<CartItem>` |
| `string \| null` | `string?` |
| `'Pending' \| 'Cancelled'` | An enum, but the values are plain text |
| `Promise<T>` | `Task<T>` |
| `Record<string, number>` | `Dictionary<string, double>` |
| `Partial<CartItem>` | The same type with every property optional |
| `CartProduct & { quantity: number }` | A type with everything from both |
| `unknown` | `object`: check it before you use it |
| `any` | `dynamic`: turns checking off. Avoid |
| `value as CartItem` | "Trust me, it is this type." **Not checked when running** |
| `value!` | The same as in C#: "this is not null" |

Often you write no type at all, because TypeScript works it out, like `var`.

**Two differences that matter:**

1. **The shape counts, not the name.** Any object with the right properties fits, without `: ICartItem`.
2. **Types don't exist when the program runs.** If the API sends something else, nothing fails at that moment. So we generate
   our types from the API (note 5), and `cartStorage.ts` really checks what it reads from localStorage.

### Narrowing: the compiler follows your checks

```ts
if (!product) {
  return <Spinner />;
}
product.name; // here TypeScript knows that product exists
```

You know this from nullable reference types in C#. Our pages use it: first handle "error", then "no data yet", and below that
the data is certain.

## 2.10 Reading a real line

From `CheckoutPage.tsx`:

```ts
items: items.map(({ productId, quantity }) => ({ productId, quantity })),
```

1. `items.map(...)`: do this for each cart item (`Select`).
2. `({ productId, quantity })` on the left: take only these two properties out of the item.
3. `({ productId, quantity })` on the right: return a new object with these two. The outer `( )` are needed, because `{`
   after `=>` would start a function body.

In C#: `items.Select(i => new { i.ProductId, i.Quantity })`. This line is why no price is ever sent to the server.

## Check yourself

1. When do you use `const` and when `let`?
2. What is the difference between `??` and `||`?
3. What does `{ ...item, quantity: 3 }` do?
4. What is wrong with `onClick={save()}`?
5. Which LINQ methods match `map`, `filter` and `find`?
6. Why can the API send wrong data although the TypeScript types are right?
7. Why is `number` good enough for our cart total?

<details><summary>Answers</summary>

1. `const` always, unless you must assign again.
2. `??` reacts to null and undefined only. `||` reacts to every falsy value, also `0` and `''`.
3. Makes a copy of `item` with quantity 3. The original doesn't change.
4. It calls `save` while drawing the page. Write `onClick={() => save()}` or `onClick={save}`.
5. `Select`, `Where`, `FirstOrDefault`.
6. Types are removed before the code runs. Nothing checks them then.
7. It is only shown. The server calculates the real total with `decimal`.
</details>

**Next:** [React basics](w2-3-react-basics.md)
