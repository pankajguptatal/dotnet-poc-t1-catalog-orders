import { describe, expect, it } from 'vitest';
import { mouseInCart } from '../../test/testData';
import {
  cartReducer,
  itemAdded,
  MAX_CART_LINES,
  quantityChanged,
  type CartState,
} from './cartSlice';
import { loadCart, saveCart } from './cartStorage';

// A reducer is a pure function: no component, store or mocks needed.
describe('cart rules (US-07)', () => {
  const cart: CartState = { items: [mouseInCart] }; // quantity 5, stock 10

  it('adding a product again increases its quantity', () => {
    const { items } = cartReducer(cart, itemAdded(mouseInCart));

    expect(items).toHaveLength(1);
    expect(items[0]?.quantity).toBe(6);
  });

  it('never goes above the stock', () => {
    const full: CartState = { items: [{ ...mouseInCart, quantity: 10 }] };

    expect(cartReducer(full, itemAdded(mouseInCart)).items[0]?.quantity).toBe(10);
  });

  it.each([0, -1, 11])('ignores the invalid quantity %i', (quantity) => {
    const action = quantityChanged({ productId: mouseInCart.productId, quantity });

    expect(cartReducer(cart, action)).toEqual(cart);
  });

  it('holds at most 20 different products', () => {
    const items = Array.from({ length: MAX_CART_LINES }, (_, index) => ({
      ...mouseInCart,
      productId: `product-${index}`,
    }));

    expect(cartReducer({ items }, itemAdded(mouseInCart)).items).toHaveLength(MAX_CART_LINES);
  });
});

describe('cart storage', () => {
  it('gives back the saved cart', () => {
    saveCart({ items: [mouseInCart] });

    expect(loadCart()).toEqual({ items: [mouseInCart] });
  });

  it.each(['{broken', '{"a":1}', '[{"productId":1}]'])('ignores bad data: %s', (saved) => {
    localStorage.setItem('shoplite.cart', saved);

    expect(loadCart()).toEqual({ items: [] });
  });
});
