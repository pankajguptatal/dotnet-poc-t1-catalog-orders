import type { StockStatus } from '../../api/shopApi.generated';

type StockBadgeProps = {
  status: StockStatus;
  quantity: number;
};

export function StockBadge({ status, quantity }: StockBadgeProps) {
  switch (status) {
    case 'InStock':
      return <span className="stock stock-in">In stock</span>;
    case 'LowStock':
      return <span className="stock stock-low">Only {quantity} left</span>;
    case 'OutOfStock':
      return <span className="stock stock-out">Out of stock</span>;
  }
}
