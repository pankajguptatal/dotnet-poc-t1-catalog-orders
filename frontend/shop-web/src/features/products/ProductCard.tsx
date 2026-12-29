import type { ProductSummary } from '../../api/types';
import { Money } from '../../components/Money';
import { StockBadge } from './StockBadge';

export function ProductCard({ product }: { product: ProductSummary }) {
  return (
    <article className="product-card">
      <p className="product-category">{product.categoryName}</p>
      <h2>{product.name}</h2>
      <Money amount={product.price} />
      <StockBadge status={product.stockStatus} quantity={product.stockQuantity} />
    </article>
  );
}
