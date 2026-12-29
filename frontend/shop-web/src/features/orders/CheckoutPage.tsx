import { Link, Navigate } from 'react-router';
import { getErrorMessage, getHttpStatus, type ApiError } from '../../api/errors';
import { usePlaceOrderMutation } from '../../api/shopApi';
import { useAppDispatch, useAppSelector } from '../../app/hooks';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import {
  cartCleared,
  selectCartItems,
  selectCartTotal,
  stockUpdated,
  type CartItem,
} from '../cart/cartSlice';
import { getMissingProductIds, getShortages } from './orderProblems';

export function CheckoutPage() {
  const dispatch = useAppDispatch();
  const items = useAppSelector(selectCartItems);
  const total = useAppSelector(selectCartTotal);
  const [placeOrder, { data: order, error, isLoading }] = usePlaceOrderMutation();

  async function handlePlaceOrder() {
    const result = await placeOrder({
      // Only ids and quantities. The server looks up the prices itself, so nobody can send their own.
      placeOrderRequest: {
        items: items.map(({ productId, quantity }) => ({ productId, quantity })),
      },
    });

    if (result.data) {
      dispatch(cartCleared());
      return;
    }

    // Remember the real stock, so the cart page only offers quantities that can be ordered.
    for (const { productId, available } of getShortages(result.error)) {
      dispatch(stockUpdated({ productId, stockQuantity: available }));
    }
  }

  // Before the empty check: after a successful order the cart is empty too.
  // "replace" removes checkout from the history, so Back doesn't return to it.
  if (order) {
    return <Navigate to={`/orders/${order.id}/confirmation`} replace />;
  }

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
      <h1>Checkout</h1>
      {error && <OrderProblem error={error} items={items} />}
      <table className="table">
        <thead>
          <tr>
            <th>Product</th>
            <th className="number">Quantity</th>
            <th className="number">Total</th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.productId}>
              <td>{item.name}</td>
              <td className="number">{item.quantity}</td>
              <td className="number">
                <Money amount={item.unitPrice * item.quantity} />
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <th colSpan={2}>Total</th>
            <td className="number">
              <Money amount={total} />
            </td>
          </tr>
        </tfoot>
      </table>
      <div className="actions">
        {/* Disabled while sending, so a double click can't place two orders. */}
        <button
          type="button"
          className="button"
          disabled={isLoading}
          onClick={() => void handlePlaceOrder()}
        >
          {isLoading ? 'Placing order...' : 'Place order'}
        </button>
        <Link to="/cart">Change cart</Link>
      </div>
    </>
  );
}

/** Says which products are the problem, not just "409 Conflict". */
function OrderProblem({ error, items }: { error: ApiError; items: CartItem[] }) {
  const nameOf = (productId: string) =>
    items.find((item) => item.productId === productId)?.name ?? 'A product';

  const lines = [
    ...getShortages(error).map(({ productId, requested, available }) => ({
      productId,
      text: `${nameOf(productId)}: you asked for ${requested}, ${available} available`,
    })),
    ...getMissingProductIds(error).map((productId) => ({
      productId,
      text: `${nameOf(productId)}: no longer sold`,
    })),
  ];

  if (lines.length > 0) {
    return (
      <div className="alert" role="alert">
        <p>Your order was not placed:</p>
        <ul>
          {lines.map((line) => (
            <li key={line.productId}>{line.text}</li>
          ))}
        </ul>
        <Link to="/cart">Change your cart</Link>
      </div>
    );
  }

  // No answer: the request may still have reached the server, so trying again could order twice.
  if (getHttpStatus(error) === undefined) {
    return (
      <div className="alert" role="alert">
        <p>We got no answer from the server, so your order may or may not have been placed.</p>
        <Link to="/orders">Check My orders before trying again</Link>
      </div>
    );
  }

  return <ErrorMessage message={getErrorMessage(error)} />;
}
