# 1. How a web page works

> **Time:** 40 minutes. **Goal:** know what happens between typing an address and seeing products, and why we use React.

## 1.1 Three languages, three jobs

The browser understands exactly three languages:

| Language | Job | Example |
|---|---|---|
| **HTML** | What is on the page | `<button>Add to cart</button>` |
| **CSS** | How it looks | `button { background: indigo; }` |
| **JavaScript** | What it does | "When clicked, add the product" |

HTML is made of **elements**. An element has a **tag** (`button`), optional **attributes** (`disabled`), and content.
Elements sit inside each other, like a tree:

```html
<article>
  <h2>Wireless Mouse</h2>
  <p>₹799.00</p>
  <button type="button" disabled>Out of stock</button>
</article>
```

The tags you meet most in ShopLite:

| Tag | Meaning |
|---|---|
| `<div>`, `<span>` | A box / a piece of text without a special meaning |
| `<h1>`, `<h2>`, `<p>` | Main heading, smaller heading, paragraph |
| `<ul>`, `<li>` | List, list item |
| `<a>` | Link |
| `<form>`, `<label>`, `<input>`, `<select>`, `<button>` | Form parts |
| `<header>`, `<nav>`, `<main>`, `<aside>`, `<footer>`, `<article>` | Like `<div>`, but they say what the part is |

Choosing the tag with the right meaning matters. A real `<button>` works with the keyboard and with screen readers
(programs that read the page aloud for blind people). A clickable `<div>` does not.

## 1.2 The DOM

The browser turns the HTML text into a tree of objects: the **DOM** (Document Object Model). JavaScript can change those
objects, and the screen follows at once. HTML is like source code; the DOM is the live object in memory.

> **Try it.** Open the shop, right-click a product name and choose **Inspect**. The **Elements** tab shows the DOM.
> Double-click a name there and change it. The page changes, but only in your browser: refresh, and it is gone.

## 1.3 Two ways to build a site

| | Server-rendered (Razor, MVC) | Single-page application (ShopLite) |
|---|---|---|
| Who builds the HTML | The server, for every page | JavaScript in the browser |
| The server sends | Finished HTML | One empty page, then only JSON |
| Clicking a link | Loads a whole new page | Swaps part of the page |
| Good at | Fast first view, search engines | Apps with many clicks and changing data |

Our one HTML page is `frontend/shop-web/index.html`. Its body has just two lines:

```html
<div id="root"></div>
<script type="module" src="/src/main.tsx"></script>
```

An empty box, and the program that fills it. **That is why our API only returns JSON:** building the page is the
browser's job.

What happens when you open http://localhost:5173:

```
1. Browser asks for /              → gets index.html (an empty box)
2. Browser loads main.tsx          → our program starts
3. React draws the header and grey placeholders in the box
4. JavaScript calls GET /api/products → your .NET API → PostgreSQL
5. JSON arrives → React draws the product cards
```

> **Try it.** Press F12, open **Network**, choose **Fetch/XHR** and refresh. You see your own API's calls. Click
> `products` and then **Response**: it is the JSON you know from Swagger.

## 1.4 Why do we need React at all?

Without a framework, you change the DOM by hand. A cart counter would look like this:

```js
let count = 0;
document.querySelector('#add').addEventListener('click', () => {
  count++;
  document.querySelector('#badge').textContent = count;           // update the header
  document.querySelector('#add').textContent = `${count} in cart`; // and the button
  // and the cart page, and the total... forget one, and the page is wrong
});
```

Every change must update every place that shows it. That becomes unmanageable.

With React, you write **what the page looks like for the current data**. React finds out what to change:

```tsx
<span>{count}</span>
```

This is the main idea of every modern framework:

| Style | You write | Compare |
|---|---|---|
| **Imperative** | The steps: find this, change that | A `foreach` loop that fills a list |
| **Declarative** | The result you want | A LINQ query |

### What all front-end frameworks have in common

| Idea | Meaning | In React |
|---|---|---|
| Components | Build a page from small, reusable parts | Functions |
| Reactivity | Data changes → the page follows | State |
| One-way data flow | Data goes from parent to child | Props |
| Routing | The URL decides the page | React Router |
| Shared state | Data that many parts need | Redux Toolkit |

### Which frameworks exist?

| Name | In one line |
|---|---|
| **React** | Very widely used. A library for the page only; you choose the router and the rest yourself |
| **Angular** | Everything included, with strict structure and dependency injection. Often feels familiar to .NET developers |
| **Vue** | Between the two, easy to start with |
| **Svelte** | Does most of its work while building, so it sends little code to the browser |
| **Blazor** | Microsoft's framework: components in C# |
| **Next.js** | Built on React; can also build pages on the server |

Our training plan asks for React. Learn components, state and props once, and the others are much easier.

## 1.5 The tools on your computer

The browser can't read TypeScript or JSX. Tools on your computer translate them.

| Tool | Job | .NET equivalent |
|---|---|---|
| **Node.js** | Runs JavaScript outside the browser. Our tools need it; the shop itself does not | .NET runtime |
| **npm** | Installs packages and runs scripts | NuGet + `dotnet` commands |
| `package.json` | Our packages and scripts | `.csproj` |
| `package-lock.json` | The exact version of every package. Commit it, never edit it | `packages.lock.json` |
| `node_modules/` | The downloaded packages. Never commit it | The NuGet package folder |
| **Vite** | Development server, and builds the final files | `dotnet watch` + `dotnet publish` |
| **TypeScript** (`tsc`) | Checks types | The C# compiler's checks |
| **ESLint** | Finds likely mistakes | Roslyn analyzers |
| **Prettier** | Formats code | `dotnet format` |

The commands, from `frontend/shop-web`:

| Command | When |
|---|---|
| `npm install` | After cloning, or when `package.json` changed |
| `npm run dev` | While working. Shows each saved change at once |
| `npm test` | Before a commit |
| `npm run lint` | Before a commit |
| `npm run build` | Checks all types and writes the final site to `dist/` |
| `npm run codegen` | After changing the API (note 5) |

`npm run dev` does **not** check types; it only translates. Your editor shows type errors, and `npm run build` fails on them.

`dependencies` in `package.json` is code the shop uses in the browser. `devDependencies` is only for our tools.

## 1.6 The dev proxy: why there is no CORS problem

The UI runs on port 5173, the API on 5080. For a browser these are two different **origins**, and by default it doesn't
let a page read answers from another origin. The server can allow it with **CORS** headers.

We avoid the question. In `vite.config.ts`:

```ts
proxy: { '/api': 'http://localhost:5080' },
```

The browser only talks to 5173. Vite passes everything under `/api` on to the .NET API. In production a reverse proxy
does the same job; that is YARP in Week 3.

## 1.7 Settings and secrets

Vite can put settings into the app through variables that start with `VITE_`, read with `import.meta.env.VITE_NAME`. We don't
need any yet. **Never put a secret there.** Everything in the front end is sent to the user, who can read it with F12.

This is the most important security rule of front-end work: **the browser belongs to the user.** They can change prices,
skip your checks and call your API directly. Checks in the UI are for comfort; checks in the API are for safety.

## Check yourself

1. What are the jobs of HTML, CSS and JavaScript?
2. What is the DOM?
3. What is inside our `index.html`, and who fills the page?
4. What does "declarative" mean? Compare it with something in C#.
5. What is the difference between `package.json` and `node_modules`?
6. Why does the browser not complain about CORS in development?
7. Why must a secret never be in front-end code?

<details><summary>Answers</summary>

1. What is on the page, how it looks, what it does.
2. The browser's live tree of objects for the page. Changing it changes the screen.
3. An empty `<div id="root">` and a script. React fills it in the browser.
4. You describe the result, not the steps. A LINQ query against a `foreach` loop.
5. The first lists the packages, like a `.csproj`. The second is the downloaded code.
6. It only talks to port 5173. Vite passes `/api` calls on to port 5080.
7. All front-end code is sent to the user, who can read it.
</details>

**Next:** [JavaScript and TypeScript for C# developers](w2-2-javascript-typescript.md)
