import { Link, useParams } from 'react-router';
import { getErrorMessage, getHttpStatus } from '../../api/errors';
import { useCancelOrderMutation, useGetOrderByIdQuery } from '../../api/shopApi';
import { DateTime } from '../../components/DateTime';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Icon } from '../../components/Icon';
import { Money } from '../../components/Money';
import { NotFoundPage } from '../../components/NotFoundPage';
import { Spinner } from '../../components/Spinner';
import { OrderStatusBadge } from './OrderStatusBadge';

export function OrderDetailPage() {
  const { id = '' } = useParams();
  const { currentData: order, error } = useGetOrderByIdQuery({ id });

  if (getHttpStatus(error) === 404) {
    return <NotFoundPage title="Order not found" />;
  }
  if (error) {
    return <ErrorMessage message={getErrorMessage(error)} />;
  }
  if (!order) {
    return <Spinner />;
  }

  return (
    <>
      <Link className="back-link" to="/orders">
        <Icon name="back" size={16} />
        My orders
      </Link>
      <div className="page-title">
        <h1>Order {order.orderNumber}</h1>
        <OrderStatusBadge status={order.status} />
      </div>
      <p className="hint">
        Placed <DateTime value={order.createdAt} />
      </p>
      <div className="with-summary">
        <ul className="panel line-list">
          {order.items.map((item) => (
            <li key={item.productId} className="line">
              <div className="line-info">
                <Link className="line-name" to={`/products/${item.productId}`}>
                  {item.productName}
                </Link>
                <p className="hint">
                  <Money amount={item.unitPrice} /> × {item.quantity}
                </p>
              </div>
              <div className="line-end">
                <Money amount={item.lineTotal} />
              </div>
            </li>
          ))}
        </ul>
        <aside className="panel summary" aria-label="Order summary">
          <h2>Order summary</h2>
          <p className="summary-row summary-total">
            <span>Total</span>
            <Money amount={order.totalAmount} />
          </p>
          <CancelOrder orderId={order.id} canCancel={order.status === 'Pending'} />
        </aside>
      </div>
    </>
  );
}

function CancelOrder({ orderId, canCancel }: { orderId: string; canCancel: boolean }) {
  const [cancelOrder, { error, isLoading }] = useCancelOrderMutation();

  function handleCancel() {
    if (window.confirm('Cancel this order? This cannot be undone.')) {
      // No code to update the page: the mutation invalidates "Orders", so the order is loaded again.
      void cancelOrder({ id: orderId });
    }
  }

  return (
    <>
      {error && <ErrorMessage message={getErrorMessage(error)} />}
      {canCancel && (
        <button
          type="button"
          className="button button-danger button-wide"
          disabled={isLoading}
          onClick={handleCancel}
        >
          {isLoading ? 'Cancelling...' : 'Cancel order'}
        </button>
      )}
    </>
  );
}
