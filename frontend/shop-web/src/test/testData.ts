import type { ProductSummaryDto } from '../api/shopApi.generated';
import type { CartItem } from '../features/cart/cartSlice';

export const mouse: ProductSummaryDto = {
  id: 'mouse-1',
  sku: 'MOUSE-1',
  name: 'Wireless Mouse',
  price: 1299,
  stockQuantity: 10,
  stockStatus: 'InStock',
  categoryId: 'cat-1',
  categoryName: 'Electronics',
};

export const keyboard: ProductSummaryDto = {
  ...mouse,
  id: 'keyboard-1',
  sku: 'KEYBOARD-1',
  name: 'Mechanical Keyboard',
  price: 4500,
  stockQuantity: 0,
  stockStatus: 'OutOfStock',
};

export const mouseInCart: CartItem = {
  productId: mouse.id,
  name: mouse.name,
  unitPrice: mouse.price,
  stockQuantity: 10,
  quantity: 5,
};
