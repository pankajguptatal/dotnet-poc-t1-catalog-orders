import { useAppDispatch, useAppSelector } from '../../app/hooks';
import {
  getMaxQuantity,
  itemAdded,
  MAX_CART_LINES,
  selectCartItems,
  type CartProduct,
} from './cartSlice';

export function AddToCartButton({ product }: { product: CartProduct }) {
  const dispatch = useAppDispatch();
  const items = useAppSelector(selectCartItems);
  const inCart = items.find((item) => item.productId === product.productId)?.quantity ?? 0;

  // A disabled button always says why. undefined = the product can be added.
  let disabledReason: string | undefined;
  if (product.stockQuantity === 0) {
    disabledReason = 'Out of stock';
  } else if (inCart >= getMaxQuantity(product.stockQuantity)) {
    disabledReason = `All ${inCart} in cart`;
  } else if (inCart === 0 && items.length >= MAX_CART_LINES) {
    disabledReason = `Cart is full (${MAX_CART_LINES} products)`;
  }

  return (
    <button
      type="button"
      className="button button-wide"
      disabled={disabledReason !== undefined}
      onClick={() => dispatch(itemAdded(product))}
    >
      {disabledReason ?? (inCart > 0 ? `Add to cart (${inCart} in cart)` : 'Add to cart')}
      <span className="visually-hidden">: {product.name}</span>
    </button>
  );
}
