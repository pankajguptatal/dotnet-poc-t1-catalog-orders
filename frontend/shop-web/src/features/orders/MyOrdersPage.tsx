import { Link, useSearchParams } from 'react-router';
import { getErrorMessage } from '../../api/errors';
import { useGetMyOrdersQuery } from '../../api/shopApi';
import { DateTime } from '../../components/DateTime';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { Pager } from '../../components/Pager';
import { Spinner } from '../../components/Spinner';
import { OrderStatusBadge } from './OrderStatusBadge';

export function MyOrdersPage() {
  const [searchParams] = useSearchParams();
  const page = Number(searchParams.get('page'));
  const { data, error, isFetching } = useGetMyOrdersQuery({
    page: Number.isInteger(page) && page > 1 ? page : undefined,
  });

  if (error) {
    return <ErrorMessage message={getErrorMessage(error)} />;
  }
  if (!data) {
    return <Spinner />;
  }
  if (data.items.length === 0) {
    return (
      <EmptyMessage icon="orders">
        <h1>No orders here</h1>
        <Link className="button" to="/">
          See all products
        </Link>
      </EmptyMessage>
    );
  }

  return (
    <div className={isFetching ? 'refreshing' : undefined} aria-busy={isFetching}>
      <h1>My orders</h1>
      <ul className="order-list">
        {data.items.map((order) => (
          <li key={order.id} className="panel order-card">
            <div>
              {/* In the CSS this link covers the whole card. */}
              <Link to={`/orders/${order.id}`}>{order.orderNumber}</Link>
              <p className="hint">
                <DateTime value={order.createdAt} /> · {order.itemCount}{' '}
                {order.itemCount === 1 ? 'product' : 'products'}
              </p>
            </div>
            <OrderStatusBadge status={order.status} />
            <Money amount={order.totalAmount} />
          </li>
        ))}
      </ul>
      <Pager page={data.page} totalPages={data.totalPages} />
    </div>
  );
}
