import { Link, useSearchParams } from 'react-router';
import type { PagedResult, ProductSummary } from '../../api/types';
import { useFetch } from '../../api/useFetch';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Pager } from '../../components/Pager';
import { Spinner } from '../../components/Spinner';
import { ProductCard } from './ProductCard';
import { ProductFilters } from './ProductFilters';
import { toProductsUrl } from './filterParams';

export function ProductListPage() {
  const [searchParams] = useSearchParams();
  const search = searchParams.get('search');

  return (
    <>
      <h1>{search ? `Results for "${search}"` : 'Products'}</h1>
      <ProductFilters />
      <ProductResults url={toProductsUrl(searchParams)} />
    </>
  );
}

function ProductResults({ url }: { url: string }) {
  const products = useFetch<PagedResult<ProductSummary>>(url);

  // TypeScript narrows the type in each case: products.data only exists under 'success'.
  switch (products.status) {
    case 'loading':
      return <Spinner />;
    case 'error':
      return <ErrorMessage message={products.message} />;
    case 'success': {
      const { items, totalCount, page, totalPages } = products.data;
      if (items.length === 0) {
        return (
          <EmptyMessage>
            <p>No products found.</p>
            <Link to="/">See all products</Link>
          </EmptyMessage>
        );
      }
      return (
        <>
          <p>{totalCount} products</p>
          <ul className="product-grid">
            {items.map((product) => (
              <li key={product.id}>
                <ProductCard product={product} />
              </li>
            ))}
          </ul>
          <Pager page={page} totalPages={totalPages} />
        </>
      );
    }
  }
}
