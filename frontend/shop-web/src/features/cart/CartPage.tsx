import { Link } from 'react-router';
import { useAppDispatch, useAppSelector } from '../../app/hooks';
import { EmptyMessage } from '../../components/EmptyMessage';
import { Money } from '../../components/Money';
import {
  cartCleared,
  getMaxQuantity,
  itemRemoved,
  quantityChanged,
  selectCartItems,
  selectCartTotal,
  type CartItem,
} from './cartSlice';

export function CartPage() {
  const dispatch = useAppDispatch();
  const items = useAppSelector(selectCartItems);
  const total = useAppSelector(selectCartTotal);

  if (items.length === 0) {
    return (
      <EmptyMessage>
        <h1>Your cart is empty</h1>
        <Link to="/">See all products</Link>
      </EmptyMessage>
    );
  }

  return (
    <>
      <h1>Cart</h1>
      <table className="table">
        <thead>
          <tr>
            <th>Product</th>
            <th className="number">Price</th>
            <th>Quantity</th>
            <th className="number">Total</th>
            <th>
              <span className="visually-hidden">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <CartRow key={item.productId} item={item} />
          ))}
        </tbody>
        <tfoot>
          <tr>
            <th colSpan={3}>Total</th>
            <td className="number">
              <Money amount={total} />
            </td>
            <td />
          </tr>
        </tfoot>
      </table>
      <p className="hint">The final price is confirmed when you place the order.</p>
      <div className="actions">
        <Link className="button" to="/checkout">
          Go to checkout
        </Link>
        <button
          type="button"
          className="button button-secondary"
          onClick={() => dispatch(cartCleared())}
        >
          Clear cart
        </button>
      </div>
    </>
  );
}

function CartRow({ item }: { item: CartItem }) {
  const dispatch = useAppDispatch();
  const maxQuantity = getMaxQuantity(item.stockQuantity);
  const quantities = Array.from({ length: maxQuantity }, (_, index) => index + 1); // 1, 2, ... max
  const isShort = item.quantity > maxQuantity; // the stock dropped after the item was added

  return (
    <tr>
      <td>
        <Link to={`/products/${item.productId}`}>{item.name}</Link>
        {isShort && <p className="field-error">Only {maxQuantity} available</p>}
      </td>
      <td className="number">
        <Money amount={item.unitPrice} />
      </td>
      <td>
        {/* A list can only give valid numbers: no empty box, letters or -5 to handle. */}
        <select
          aria-label={`Quantity of ${item.name}`}
          value={item.quantity}
          onChange={(event) =>
            dispatch(
              quantityChanged({
                productId: item.productId,
                quantity: Number(event.target.value),
              }),
            )
          }
        >
          {quantities.map((quantity) => (
            <option key={quantity}>{quantity}</option>
          ))}
          {isShort && <option disabled>{item.quantity}</option>}
        </select>
      </td>
      <td className="number">
        <Money amount={item.unitPrice * item.quantity} />
      </td>
      <td>
        <button
          type="button"
          className="button button-secondary"
          onClick={() => dispatch(itemRemoved(item.productId))}
        >
          Remove<span className="visually-hidden">: {item.name}</span>
        </button>
      </td>
    </tr>
  );
}
