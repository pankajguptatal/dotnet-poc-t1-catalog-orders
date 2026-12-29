import { Link, useParams } from 'react-router';
import { getErrorMessage, getHttpStatus } from '../../api/errors';
import { useCancelOrderMutation, useGetOrderByIdQuery } from '../../api/shopApi';
import { DateTime } from '../../components/DateTime';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { NotFoundPage } from '../../components/NotFoundPage';
import { Spinner } from '../../components/Spinner';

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
      <h1>Order {order.orderNumber}</h1>
      <p>
        Placed <DateTime value={order.createdAt} />. Status: <strong>{order.status}</strong>
      </p>
      <table className="table">
        <thead>
          <tr>
            <th>Product</th>
            <th className="number">Price</th>
            <th className="number">Quantity</th>
            <th className="number">Total</th>
          </tr>
        </thead>
        <tbody>
          {order.items.map((item) => (
            <tr key={item.productId}>
              <td>
                <Link to={`/products/${item.productId}`}>{item.productName}</Link>
              </td>
              <td className="number">
                <Money amount={item.unitPrice} />
              </td>
              <td className="number">{item.quantity}</td>
              <td className="number">
                <Money amount={item.lineTotal} />
              </td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr>
            <th colSpan={3}>Total</th>
            <td className="number">
              <Money amount={order.totalAmount} />
            </td>
          </tr>
        </tfoot>
      </table>
      <CancelOrder orderId={order.id} canCancel={order.status === 'Pending'} />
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
          className="button button-secondary"
          disabled={isLoading}
          onClick={handleCancel}
        >
          {isLoading ? 'Cancelling...' : 'Cancel order'}
        </button>
      )}
    </>
  );
}
