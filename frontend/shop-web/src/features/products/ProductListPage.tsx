import { useEffect, useState } from 'react';
import { getProducts } from '../../api/products';
import type { LoadState, PagedResult, ProductSummary } from '../../api/types';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Spinner } from '../../components/Spinner';
import { ProductCard } from './ProductCard';

export function ProductListPage({ search }: { search: string }) {
  const [state, setState] = useState<LoadState<PagedResult<ProductSummary>>>({ status: 'loading' });

  useEffect(() => {
    const controller = new AbortController(); // like CancellationTokenSource

    async function loadProducts() {
      try {
        const data = await getProducts(search, controller.signal);
        setState({ status: 'success', data });
      } catch (error) {
        if (controller.signal.aborted) {
          return; // we cancelled it ourselves, so it is not an error to show
        }
        const message = error instanceof Error ? error.message : 'Could not load products.';
        setState({ status: 'error', message });
      }
    }

    void loadProducts();

    return () => controller.abort(); // cleanup, like Dispose(): cancel when the page goes away
  }, [search]);

  // TypeScript narrows the type in each case: state.data only exists under 'success'.
  switch (state.status) {
    case 'loading':
      return <Spinner />;
    case 'error':
      return <ErrorMessage message={state.message} />;
    case 'success':
      return <ProductResults result={state.data} search={search} />;
  }
}

type ProductResultsProps = {
  result: PagedResult<ProductSummary>;
  search: string;
};

function ProductResults({ result, search }: ProductResultsProps) {
  return (
    <>
      <h1>{search ? `Results for "${search}"` : 'Products'}</h1>
      {result.items.length === 0 ? (
        <p className="message">No products found.</p>
      ) : (
        <>
          <p>
            Showing {result.items.length} of {result.totalCount} products
          </p>
          <ul className="product-grid">
            {result.items.map((product) => (
              <li key={product.id}>
                <ProductCard product={product} />
              </li>
            ))}
          </ul>
        </>
      )}
    </>
  );
}
