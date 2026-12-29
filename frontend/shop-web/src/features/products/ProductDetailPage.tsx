import { useParams } from 'react-router';
import type { Product } from '../../api/types';
import { useFetch } from '../../api/useFetch';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { NotFoundPage } from '../../components/NotFoundPage';
import { Spinner } from '../../components/Spinner';
import { StockBadge } from './StockBadge';

export function ProductDetailPage() {
  // :id from the route "products/:id". TypeScript can't know the route, so its type is string | undefined.
  const { id = '' } = useParams();
  const product = useFetch<Product>(`/api/products/${encodeURIComponent(id)}`);

  switch (product.status) {
    case 'loading':
      return <Spinner />;
    case 'error':
      return product.httpStatus === 404 ? (
        <NotFoundPage title="Product not found" />
      ) : (
        <ErrorMessage message={product.message} />
      );
    case 'success':
      return <ProductDetail product={product.data} />;
  }
}

function ProductDetail({ product }: { product: Product }) {
  return (
    <article className="product-detail">
      <p className="product-category">{product.category.name}</p>
      <h1>{product.name}</h1>
      <Money amount={product.price} />
      <StockBadge status={product.stockStatus} quantity={product.stockQuantity} />
      {product.description && <p>{product.description}</p>}
      <p>SKU: {product.sku}</p>
    </article>
  );
}
