import { useSearchParams } from 'react-router';
import type { Category } from '../../api/types';
import { useFetch } from '../../api/useFetch';
import { withFilter, type ProductFilterName } from './filterParams';

export function ProductFilters() {
  const [searchParams, setSearchParams] = useSearchParams();
  const categories = useFetch<Category[]>('/api/categories');

  // No useState here: the URL is the state, so a filtered page can be refreshed, shared or bookmarked.
  function changeFilter(name: ProductFilterName, value: string) {
    setSearchParams(withFilter(searchParams, name, value));
  }

  return (
    <div className="product-filters">
      <label>
        Category
        <select
          value={searchParams.get('categoryId') ?? ''}
          onChange={(event) => changeFilter('categoryId', event.target.value)}
        >
          <option value="">All categories</option>
          {categories.status === 'success' &&
            categories.data.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name} ({category.productCount})
              </option>
            ))}
        </select>
      </label>
      <label>
        Sort by
        <select
          value={searchParams.get('sort') ?? ''}
          onChange={(event) => changeFilter('sort', event.target.value)}
        >
          <option value="">Name</option>
          <option value="price">Price: low to high</option>
          <option value="-price">Price: high to low</option>
          <option value="newest">Newest</option>
        </select>
      </label>
      {categories.status === 'error' && <p role="alert">Categories could not be loaded.</p>}
    </div>
  );
}
