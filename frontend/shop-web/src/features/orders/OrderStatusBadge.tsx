import type { OrderStatus } from '../../api/shopApi.generated';

// Record<OrderStatus, ...>: if the API gets a new status, this file stops compiling until it has a colour.
const colours: Record<OrderStatus, string> = {
  Pending: 'badge-amber',
  Confirmed: 'badge-indigo',
  Shipped: 'badge-indigo',
  Delivered: 'badge-green',
  Cancelled: 'badge-grey',
};

export function OrderStatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`badge ${colours[status]}`}>{status}</span>;
}
