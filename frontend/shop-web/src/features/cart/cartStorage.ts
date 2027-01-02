import type { CartItem, CartState } from './cartSlice';

const STORAGE_KEY = 'shoplite.cart';

/** Reads the saved cart. Anyone can edit localStorage, so anything unexpected gives an empty cart. */
export function loadCart(): CartState {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
    return { items: Array.isArray(saved) ? saved.filter(isCartItem) : [] };
  } catch {
    return { items: [] }; // broken JSON, or storage blocked by the browser
  }
}

export function saveCart(cart: CartState): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(cart.items));
  } catch {
    // Storage full or blocked: the cart still works until the page is closed.
  }
}

function isCartItem(value: unknown): value is CartItem {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const item = value as Partial<CartItem>;
  return (
    typeof item.productId === 'string' &&
    typeof item.name === 'string' &&
    typeof item.unitPrice === 'number' &&
    Number.isInteger(item.stockQuantity) &&
    Number.isInteger(item.quantity) &&
    Number(item.quantity) >= 1
  );
}
