# 6. Styling

> **Time:** 30 minutes. **Goal:** read our CSS, change a colour, and explain the layout and the photos.

## 6.1 CSS in five minutes

A rule says **which** elements, and **how** they look:

```css
.hint {
  font-size: 0.9rem;
  color: gray;
}
```

`.hint` is a **selector**. It finds every element with `className="hint"`. (These selectors have nothing to do with Redux selectors.)

| Selector | Finds |
|---|---|
| `p` | Every `<p>` |
| `.button` | Elements with the class `button` |
| `.line .product-image` | A `product-image` somewhere inside a `line` |
| `.button:hover` | A button under the mouse |
| `.button:disabled` | A disabled button |

If two rules disagree, the more specific one wins; if they are equally specific, the later one wins.

**The box model.** Every element is a box:

```
margin   space outside, to other elements
  border
    padding   space inside the border
      content
```

**Units:** `px` is a fixed size. `1rem` is the normal text size, usually 16 px, and it follows the user's setting. `1fr` is one share of the free space.

## 6.2 Layout: flex and grid

| | Use for | In ShopLite |
|---|---|---|
| **Flexbox** (`display: flex`) | Things in one row or one column | Header, a cart line |
| **Grid** (`display: grid`) | Rows and columns | Product cards, the form |

The whole product grid is this:

```css
.product-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
  gap: 1.25rem;
}
```

"As many columns as fit, each at least 230 px wide, sharing the free space."

## 6.3 Our files

`index.css` loads five files from `src/styles`:

| File | Content |
|---|---|
| `base.css` | Colours, text, buttons, badges, messages |
| `layout.css` | Header, footer, pager, two-column pages |
| `products.css` | Cards, filters, detail page |
| `cart-orders.css` | Cart, checkout, orders |
| `form.css` | New product form |

The colours are **variables** at the top of `base.css`, like constants in C#:

```css
:root { --accent: #4f46e5; }
.button { background: var(--accent); }
```

> **Try it.** In `base.css`, set `--accent` to `#0d9488`. Buttons, links and the cart count turn teal at once.

We use plain CSS. Many projects use **Tailwind** (many small ready-made classes) or a component library such as **MUI**. They save time in large projects, but they are
one more thing to learn and explain.

## 6.4 Phones

A **media query** applies rules only at certain widths:

```css
@media (width <= 900px) {
  .with-summary { grid-template-columns: minmax(0, 1fr); } /* one column instead of two */
}
```

> **Try it.** Press F12, then Ctrl+Shift+M, and choose a phone. The order summary moves below the cart.

## 6.5 Two details a reviewer may ask about

**The clickable card.** The whole card opens the product, but there is only one real link: the name. In the CSS, an invisible layer that belongs to the link (`::after`) covers the
card. The "Add to cart" button lies above that layer with `z-index: 1`. Otherwise a click on the button would open the product.

**The photos:**

1. At startup, `ProductImageSeeder` in the API saves `/images/products/mouse.webp` in the product.
2. The API returns it as `imageUrl`.
3. `ProductImage.tsx` shows it. If there is no address, or the photo can't be loaded (`onError`), it shows the category's icon.
4. `loading="lazy"` loads photos further down only when you scroll to them.

The files are in `public/images/products`. Some licences ask us to name the photographer, so the footer links to `CREDITS.md`.

## 6.6 Accessibility

People use the shop with a keyboard, or with a screen reader. What we do for them:

- Real buttons, links and labels.
- A clear outline on the element that has the keyboard (`:focus-visible`).
- `aria-label` where there is only an icon. `aria-` attributes give extra information to screen readers.
- `alt=""` on photos, because the product name is next to them and would be read twice.
- Status labels have text, not only a colour.
- No animations for people who turned them off (`prefers-reduced-motion`).

> **Try it.** Put the mouse away. Press Tab to move, and Enter to choose. Put a product in the cart.

## Check yourself

1. What is the difference between margin and padding?
2. When do you use flex, and when grid?
3. How do you change the shop's main colour?
4. What does a media query do?
5. Why does the "Add to cart" button need `z-index`?
6. What does the shop show if a photo is missing?

<details><summary>Answers</summary>

1. Margin is the space outside the border, padding the space inside it.
2. Flex for one row or column, grid for rows and columns together.
3. Change `--accent` in `base.css`, and its darker and softer versions next to it.
4. It applies rules only at certain screen widths.
5. The product link covers the whole card. The button must lie above it.
6. The icon of the product's category.
</details>

**Next:** [Testing](w2-7-testing.md)
