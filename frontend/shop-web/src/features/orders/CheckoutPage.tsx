import { Link, Navigate } from 'react-router';
import { getErrorMessage, getHttpStatus, type ApiError } from '../../api/errors';
import { usePlaceOrderMutation } from '../../api/shopApi';
import { useAppDispatch, useAppSelector } from '../../app/hooks';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { ProductImage } from '../../components/ProductImage';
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
      <h1>Checkout</h1>
      {error && <OrderProblem error={error} items={items} />}
      <div className="with-summary">
        <ul className="panel line-list">
          {items.map((item) => (
            <li key={item.productId} className="line">
              <ProductImage imageUrl={item.imageUrl} categoryName={item.categoryName} />
              <div className="line-info">
                <span className="line-name">{item.name}</span>
                <p className="hint">
                  <Money amount={item.unitPrice} /> × {item.quantity}
                </p>
              </div>
              <div className="line-end">
                <Money amount={item.unitPrice * item.quantity} />
              </div>
            </li>
          ))}
        </ul>
        <aside className="panel summary" aria-label="Order summary">
          <h2>Order summary</h2>
          <p className="summary-row summary-total">
            <span>Total</span>
            <Money amount={total} />
          </p>
          {/* Disabled while sending, so a double click can't place two orders. */}
          <button
            type="button"
            className="button button-wide"
            disabled={isLoading}
            onClick={() => void handlePlaceOrder()}
          >
            {isLoading ? 'Placing order...' : 'Place order'}
          </button>
          <Link className="text-button" to="/cart">
            Change cart
          </Link>
        </aside>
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
