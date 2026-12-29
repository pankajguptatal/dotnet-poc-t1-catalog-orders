import { Link, useSearchParams } from 'react-router';
import { getErrorMessage } from '../../api/errors';
import { useGetMyOrdersQuery } from '../../api/shopApi';
import { DateTime } from '../../components/DateTime';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { Pager } from '../../components/Pager';
import { Spinner } from '../../components/Spinner';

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
      <EmptyMessage>
        <h1>No orders here</h1>
        <Link to="/">See all products</Link>
      </EmptyMessage>
    );
  }

  return (
    <div className={isFetching ? 'refreshing' : undefined} aria-busy={isFetching}>
      <h1>My orders</h1>
      <table className="table">
        <thead>
          <tr>
            <th>Order</th>
            <th>Date</th>
            <th className="number">Items</th>
            <th className="number">Total</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {data.items.map((order) => (
            <tr key={order.id}>
              <td>
                <Link to={`/orders/${order.id}`}>{order.orderNumber}</Link>
              </td>
              <td>
                <DateTime value={order.createdAt} />
              </td>
              <td className="number">{order.itemCount}</td>
              <td className="number">
                <Money amount={order.totalAmount} />
              </td>
              <td>{order.status}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <Pager page={data.page} totalPages={data.totalPages} />
    </div>
  );
}
