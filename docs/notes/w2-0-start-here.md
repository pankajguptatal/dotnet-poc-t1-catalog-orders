# Week 2 notes: start here

These notes are for **a backend developer who has never used React**. You need C#, HTTP and REST, and nothing else.
Every example comes from ShopLite, in `frontend/shop-web/src`.

## Read in this order

| # | Note | You learn | Time | Tasks |
|---|---|---|---|---|
| 1 | [How a web page works](w2-1-how-the-web-works.md) | Browser, HTML, CSS, JavaScript, what a framework is, npm and Vite | 40 min | T2.07 |
| 2 | [JavaScript and TypeScript for C# developers](w2-2-javascript-typescript.md) | How to read the code | 50 min | T2.02 |
| 3 | [React basics](w2-3-react-basics.md) | Components, props, state, events, lists, forms, effects | 90 min | T2.01, T2.02 |
| 4 | [Pages and URLs](w2-4-pages-and-urls.md) | React Router, filters in the URL, the search box | 40 min | T2.07 |
| 5 | [Server data and the cart](w2-5-server-data-and-cart.md) | Redux Toolkit and RTK Query | 70 min | T2.12 |
| 6 | [Styling](w2-6-styling.md) | CSS basics and how our design is built | 30 min | extra |
| 7 | [Testing](w2-7-testing.md) | Vitest, Testing Library, MSW | 30 min | T2.18 |
| 8 | [Walk through the app](w2-8-app-walkthrough.md) | Follow four clicks from button to database, exercises, reviewer questions | 60 min | all |

**Little time before the demo?** Read 1, 3 and 8. They cover most of what a reviewer asks.

## How to study

1. Start the app, so you can try things while you read:
   ```powershell
   dotnet run --project src/ShopLite.Api            # terminal 1, from the project folder
   cd frontend/shop-web; npm run dev                # terminal 2, from the project folder
   ```
2. Do the **Try it** boxes. Changing one line and watching the page teaches more than reading.
3. Undo your experiments: `git restore frontend/shop-web/src` puts back every changed file in that folder. **Commit any work
   you want to keep first**, because this can't be undone.
   It doesn't remove **new** files, so delete those yourself (`Playground.tsx`, `CartPage.test.tsx`).
4. Answer the questions at the end of each note before you open the answers.

You don't have to understand everything the first time. Notes 3 and 5 are the hardest; read them twice.

## The whole app in ten sentences

1. The browser loads one almost empty HTML page and our JavaScript.
2. React runs that JavaScript and draws the page.
3. The page is built from **components**: functions that return HTML-like code.
4. A component gets its input as **props**, like method parameters.
5. A component can remember a value with **state**. When state changes, React runs the function again and updates the page.
6. **React Router** looks at the URL and picks which page component to show.
7. **RTK Query** calls our .NET API and keeps the answers in a cache.
8. The **cart** lives in a **Redux** store in the browser, and is saved in localStorage.
9. **TypeScript** checks our types while we write; **CSS** makes it look good.
10. The server never trusts the browser: it checks every value and sets every price itself.

## .NET to front end

| You know | Front end | Note |
|---|---|---|
| .NET runtime | The browser (and Node.js on your computer) | 1 |
| NuGet, `.csproj` | npm, `package.json` | 1 |
| `dotnet watch` | `npm run dev` (Vite) | 1 |
| C# | TypeScript | 2 |
| Razor partial, Blazor component | React component | 3 |
| Method parameters | Props | 3 |
| `MapGet("/products/{id}")` | `<Route path="products/:id">` | 4 |
| `HttpClient` + `IMemoryCache` | RTK Query | 5 |
| A singleton with the app's state | Redux store | 5 |
| MSTest | Vitest | 7 |

These comparisons help you start. They are not exact; each note says where the difference matters.

## Glossary

| Word | Meaning |
|---|---|
| **API client** | Code that calls the API. Ours is generated from Swagger |
| **Bundle** | All our JavaScript packed into few files for the browser |
| **Cache** | A saved copy of an answer, so we don't ask again |
| **Component** | A function that returns a piece of the page |
| **DOM** | The browser's own object tree of the page. Changing it changes the screen |
| **Hook** | A React function whose name starts with `use`, such as `useState` |
| **Immutable** | Never changed; you make a changed copy instead |
| **JSX** | The HTML-like code inside JavaScript or TypeScript. Files end in `.tsx` |
| **Mount / unmount** | A component appears on the page / is removed from it |
| **Mutation** (RTK Query) | A request that changes data: POST, PUT, DELETE |
| **Props** | A component's input |
| **Query** (RTK Query) | A request that reads data: GET |
| **Reducer** | A function: current state + what happened → new state |
| **Render** | React runs a component function to see what the page should look like |
| **Selector** | A function that reads one thing from the Redux store |
| **SPA** | Single-page application: one HTML page, JavaScript shows the rest |
| **State** | A value a component remembers. Changing it makes React render again |
| **Store** | The one object that holds the Redux state |
