import { Link, useSearchParams } from 'react-router';
import { getErrorMessage } from '../../api/errors';
import { useGetProductsQuery } from '../../api/shopApi';
import type { GetProductsApiArg } from '../../api/shopApi.generated';
import { EmptyMessage } from '../../components/EmptyMessage';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Pager } from '../../components/Pager';
import { Spinner } from '../../components/Spinner';
import { ProductCard } from './ProductCard';
import { ProductFilters } from './ProductFilters';
import { toProductsQuery } from './filterParams';

export function ProductListPage() {
  const [searchParams] = useSearchParams();
  const search = searchParams.get('search');

  return (
    <>
      <h1>{search ? `Results for "${search}"` : 'Products'}</h1>
      <ProductFilters />
      <ProductResults query={toProductsQuery(searchParams)} />
    </>
  );
}

function ProductResults({ query }: { query: GetProductsApiArg }) {
  // While the next page loads, "data" still holds the previous one. Showing it, dimmed, avoids a flicker.
  const { data, error, isFetching } = useGetProductsQuery(query);

  if (error) {
    return <ErrorMessage message={getErrorMessage(error)} />;
  }
  if (!data) {
    return <Spinner />;
  }
  if (data.items.length === 0) {
    return (
      <EmptyMessage>
        <p>No products found.</p>
        <Link to="/">See all products</Link>
      </EmptyMessage>
    );
  }

  return (
    <div className={isFetching ? 'refreshing' : undefined} aria-busy={isFetching}>
      <p>{data.totalCount} products</p>
      <ul className="product-grid">
        {data.items.map((product) => (
          <li key={product.id}>
            <ProductCard product={product} />
          </li>
        ))}
      </ul>
      <Pager page={data.page} totalPages={data.totalPages} />
    </div>
  );
}
