import { useParams } from 'react-router';
import { getErrorMessage, getHttpStatus } from '../../api/errors';
import { useGetProductByIdQuery } from '../../api/shopApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { NotFoundPage } from '../../components/NotFoundPage';
import { Spinner } from '../../components/Spinner';
import { AddToCartButton } from '../cart/AddToCartButton';
import { StockBadge } from './StockBadge';

export function ProductDetailPage() {
  // :id from the route "products/:id". TypeScript can't know the route, so its type is string | undefined.
  const { id = '' } = useParams();

  // currentData, not data: never show the previous product under this product's URL.
  const { currentData: product, error } = useGetProductByIdQuery({ id });

  if (getHttpStatus(error) === 404) {
    return <NotFoundPage title="Product not found" />;
  }
  if (error) {
    return <ErrorMessage message={getErrorMessage(error)} />;
  }
  if (!product) {
    return <Spinner />;
  }

  return (
    <article className="product-detail">
      <p className="product-category">{product.category.name}</p>
      <h1>{product.name}</h1>
      <Money amount={product.price} />
      <StockBadge status={product.stockStatus} quantity={product.stockQuantity} />
      {product.description && <p>{product.description}</p>}
      <p>SKU: {product.sku}</p>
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
