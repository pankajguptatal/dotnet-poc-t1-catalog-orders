import { Link } from 'react-router';
import { useAppDispatch, useAppSelector } from '../../app/hooks';
import { EmptyMessage } from '../../components/EmptyMessage';
import { Money } from '../../components/Money';
import { ProductImage } from '../../components/ProductImage';
import {
  cartCleared,
  getMaxQuantity,
  itemRemoved,
  selectCartCount,
  selectCartItems,
  selectCartTotal,
  type CartItem,
} from './cartSlice';
import { QuantityStepper } from './QuantityStepper';

export function CartPage() {
  const dispatch = useAppDispatch();
  const items = useAppSelector(selectCartItems);
  const count = useAppSelector(selectCartCount);
  const total = useAppSelector(selectCartTotal);

  if (items.length === 0) {
    return (
      <EmptyMessage icon="cart">
        <h1>Your cart is empty</h1>
        <Link className="button" to="/">
          See all products
        </Link>
      </EmptyMessage>
    );
  }

  return (
    <>
      <div className="page-title">
        <h1>Cart</h1>
        <button type="button" className="text-button" onClick={() => dispatch(cartCleared())}>
          Clear cart
        </button>
      </div>
      <div className="with-summary">
        <ul className="panel line-list">
          {items.map((item) => (
            <CartLine key={item.productId} item={item} />
          ))}
        </ul>
        <aside className="panel summary" aria-label="Order summary">
          <h2>Order summary</h2>
          <p className="summary-row">
            <span>Units</span>
            <span>{count}</span>
          </p>
          <p className="summary-row summary-total">
            <span>Total</span>
            <Money amount={total} />
          </p>
          <Link className="button button-wide" to="/checkout">
            Go to checkout
          </Link>
          <p className="hint">The final price is confirmed when you place the order.</p>
        </aside>
      </div>
    </>
  );
}

function CartLine({ item }: { item: CartItem }) {
  const dispatch = useAppDispatch();
  const maxQuantity = getMaxQuantity(item.stockQuantity);
  const isShort = item.quantity > maxQuantity; // the stock dropped after the item was added

  return (
    <li className="line">
      <ProductImage imageUrl={item.imageUrl} categoryName={item.categoryName} />
      <div className="line-info">
        <Link className="line-name" to={`/products/${item.productId}`}>
          {item.name}
        </Link>
        <p className="hint">
          <Money amount={item.unitPrice} /> each
        </p>
        {isShort && <p className="field-error">Only {maxQuantity} available</p>}
      </div>
      <QuantityStepper item={item} />
      <div className="line-end">
        <Money amount={item.unitPrice * item.quantity} />
        <button
          type="button"
          className="text-button"
          onClick={() => dispatch(itemRemoved(item.productId))}
        >
          Remove<span className="visually-hidden">: {item.name}</span>
        </button>
      </div>
    </li>
  );
}
