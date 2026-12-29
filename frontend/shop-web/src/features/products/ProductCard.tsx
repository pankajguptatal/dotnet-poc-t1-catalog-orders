import { Link } from 'react-router';
import type { ProductSummaryDto } from '../../api/shopApi.generated';
import { Money } from '../../components/Money';
import { ProductImage } from '../../components/ProductImage';
import { AddToCartButton } from '../cart/AddToCartButton';
import { StockBadge } from './StockBadge';

export function ProductCard({ product }: { product: ProductSummaryDto }) {
  const isOutOfStock = product.stockStatus === 'OutOfStock';

  return (
    <article className={isOutOfStock ? 'product-card product-card-out' : 'product-card'}>
      <div className="product-card-photo">
        <ProductImage imageUrl={product.imageUrl} categoryName={product.categoryName} />
        {/* Out of stock is already on the button. */}
        {!isOutOfStock && (
          <StockBadge status={product.stockStatus} quantity={product.stockQuantity} />
        )}
      </div>
      <div className="product-card-body">
        <p className="product-category">{product.categoryName}</p>
        <h2>
          {/* In the CSS this link covers the whole card, so a click on the photo works too. */}
          <Link to={`/products/${product.id}`}>{product.name}</Link>
        </h2>
        <Money amount={product.price} />
        <AddToCartButton
          product={{
            productId: product.id,
            name: product.name,
            unitPrice: product.price,
            stockQuantity: product.stockQuantity,
            imageUrl: product.imageUrl,
            categoryName: product.categoryName,
          }}
        />
      </div>
    </article>
  );
}
