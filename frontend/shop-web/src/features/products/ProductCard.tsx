import { Link } from 'react-router';
import type { ProductSummaryDto } from '../../api/shopApi.generated';
import { Money } from '../../components/Money';
import { AddToCartButton } from '../cart/AddToCartButton';
import { StockBadge } from './StockBadge';

export function ProductCard({ product }: { product: ProductSummaryDto }) {
  return (
    <article className="product-card">
      <p className="product-category">{product.categoryName}</p>
      <h2>
        <Link to={`/products/${product.id}`}>{product.name}</Link>
      </h2>
      <Money amount={product.price} />
      <StockBadge status={product.stockStatus} quantity={product.stockQuantity} />
      <AddToCartButton
        product={{
          productId: product.id,
          name: product.name,
          unitPrice: product.price,
          stockQuantity: product.stockQuantity,
        }}
      />
    </article>
  );
}
