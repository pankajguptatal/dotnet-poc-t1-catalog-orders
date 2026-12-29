import { createSlice, type PayloadAction } from '@reduxjs/toolkit';

/** Limits of POST /api/orders (US-08). The server checks them again. */
export const MAX_CART_LINES = 20;
export const MAX_LINE_QUANTITY = 100;

/** What the cart needs to know about a product. The price is indicative: the server sets the final one. */
export type CartProduct = {
  productId: string;
  name: string;
  unitPrice: number;
  stockQuantity: number; // as last seen; the server has the real number
  imageUrl?: string | null; // optional: carts saved before we had photos don't have these two
  categoryName?: string;
};

export type CartItem = CartProduct & { quantity: number };

export type CartState = { items: CartItem[] };

const initialState: CartState = { items: [] };

/** The most units of a product one order can have. */
export function getMaxQuantity(stockQuantity: number): number {
  return Math.min(stockQuantity, MAX_LINE_QUANTITY);
}

const cartSlice = createSlice({
  name: 'cart',
  initialState,
  // These look like they change the state, but Immer turns the changes into a new, immutable copy.
  reducers: {
    itemAdded(state, action: PayloadAction<CartProduct>) {
      const product = action.payload;
      const maxQuantity = getMaxQuantity(product.stockQuantity);
      const existing = state.items.find((item) => item.productId === product.productId);

      if (existing) {
        const quantity = Math.max(1, Math.min(existing.quantity + 1, maxQuantity));
        Object.assign(existing, product, { quantity }); // also takes over the latest price and stock
      } else if (maxQuantity > 0 && state.items.length < MAX_CART_LINES) {
        state.items.push({ ...product, quantity: 1 });
      }
    },
    quantityChanged(state, action: PayloadAction<{ productId: string; quantity: number }>) {
      const { productId, quantity } = action.payload;
      const item = state.items.find((item) => item.productId === productId);
      if (item && quantity >= 1 && quantity <= getMaxQuantity(item.stockQuantity)) {
        item.quantity = quantity;
      }
    },
    /** The server told us the real stock. The quantity stays, so the user decides what to do about it. */
    stockUpdated(state, action: PayloadAction<{ productId: string; stockQuantity: number }>) {
      const { productId, stockQuantity } = action.payload;
      const item = state.items.find((item) => item.productId === productId);
      if (item) {
        item.stockQuantity = stockQuantity;
      }
    },
    itemRemoved(state, action: PayloadAction<string>) {
      state.items = state.items.filter((item) => item.productId !== action.payload);
    },
    cartCleared(state) {
      state.items = [];
    },
  },
  // Selectors: calculated from the state, never stored in it, so totals can't get out of step.
  selectors: {
    selectCartItems: (state) => state.items,
    selectCartCount: (state) => state.items.reduce((sum, item) => sum + item.quantity, 0),
    selectCartTotal: (state) =>
      state.items.reduce((sum, item) => sum + item.unitPrice * item.quantity, 0),
  },
});

export const cartReducer = cartSlice.reducer;
export const { itemAdded, quantityChanged, stockUpdated, itemRemoved, cartCleared } =
  cartSlice.actions;
export const { selectCartItems, selectCartCount, selectCartTotal } = cartSlice.selectors;
