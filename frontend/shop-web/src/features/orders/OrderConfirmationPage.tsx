import { Link, useParams } from 'react-router';
import { getErrorMessage, getHttpStatus } from '../../api/errors';
import { useGetOrderByIdQuery } from '../../api/shopApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { NotFoundPage } from '../../components/NotFoundPage';
import { Spinner } from '../../components/Spinner';

/** Loads the order by the id in the URL, so the page still works after a refresh. */
export function OrderConfirmationPage() {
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
    <div className="message">
      <h1>Thank you for your order</h1>
      <p>
        Your order number is <strong>{order.orderNumber}</strong>.
      </p>
      <p>
        Total: <Money amount={order.totalAmount} />
      </p>
      <p>
        <Link to={`/orders/${order.id}`}>View order</Link>
      </p>
      <p>
        <Link to="/">Continue shopping</Link>
      </p>
    </div>
  );
}
