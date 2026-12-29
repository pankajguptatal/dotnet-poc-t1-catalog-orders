import type { StockStatus } from '../../api/shopApi.generated';

type StockBadgeProps = {
  status: StockStatus;
  quantity: number;
};

export function StockBadge({ status, quantity }: StockBadgeProps) {
  switch (status) {
    case 'InStock':
      return <span className="badge badge-green">In stock</span>;
    case 'LowStock':
      return <span className="badge badge-amber">Only {quantity} left</span>;
    case 'OutOfStock':
      return <span className="badge badge-red">Out of stock</span>;
  }
}
