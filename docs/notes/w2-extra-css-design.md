# Week 2 · Extra: how the new design works

> Time box: **30 minutes**. All CSS is in `frontend/shop-web/src/styles`.

## 1. Design variables

`base.css` starts with values such as `--accent: #4f46e5`. Every other rule uses `var(--accent)`. Change that one line
and every button, link and selected category changes colour. It is the same idea as a constant in C#.

## 2. Five techniques worth knowing

| Technique | What it does | Where |
|---|---|---|
| `grid-template-columns: repeat(auto-fill, minmax(230px, 1fr))` | As many columns as fit, no media query needed | `.product-grid` |
| `aspect-ratio: 4 / 3` + `object-fit: cover` | Every photo gets the same shape and is cropped, never stretched. The space is kept while it loads | `.product-image` |
| `position: sticky` | The header and the order summary stay visible while scrolling | `.site-header`, `.summary` |
| Stretched link: `a::after { inset: 0 }` | The whole card is clickable, but it is still one real link | `.product-card h2 a` |
| `@media (width <= 560px)` | Different layout on a phone | end of each file |

The "Add to cart" button has `z-index: 1`, so it lies above the stretched link. Without it, a click on the button would
open the product.

## 3. Photos

1. `ProductImageSeeder` (API) writes `/images/products/mouse.webp` into the product.
2. The API returns it as `imageUrl`.
3. `ProductImage.tsx` shows it. No address, or a broken one, gives the category's icon (`onError`).
4. `loading="lazy"` waits with photos further down until the user scrolls to them.

The photos are free to use, but nine need their author named (CC BY). That is why the footer links to `CREDITS.md`.

## 4. Accessibility

- `:focus-visible` shows a clear outline for keyboard users.
- `prefers-reduced-motion` turns animations off for people who asked for that in their system.
- Photos have `alt=""`, because the product name is next to them and would be read twice.
- Colour is never the only sign: a status label also has its text.

## 5. Self-check

1. How would you change the shop to teal?
2. Why does the Add to cart button need `z-index`?
3. What happens when a photo's address is wrong?
4. Why do we use `aspect-ratio` on photos that are already 4:3?

<details><summary>Answers</summary>

1. Change `--accent`, `--accent-dark` and `--accent-soft` in `base.css`.
2. The product link covers the whole card; the button must lie above it.
3. `onError` runs, and the category's icon is shown.
4. The browser knows the height before the photo has loaded, so the page doesn't jump. Photos from other addresses may
   have any shape.
</details>
