import { useSearchParams } from 'react-router';
import { useGetCategoriesQuery } from '../../api/shopApi';
import { withFilter, type ProductFilterName } from './filterParams';

export function ProductFilters() {
  const [searchParams, setSearchParams] = useSearchParams();
  const { data: categories = [], isError } = useGetCategoriesQuery();
  const selectedId = searchParams.get('categoryId') ?? '';

  // No useState here: the URL is the state, so a filtered page can be refreshed, shared or bookmarked.
  function changeFilter(name: ProductFilterName, value: string) {
    setSearchParams(withFilter(searchParams, name, value));
  }

  return (
    <div className="product-filters">
      <div className="chips" role="group" aria-label="Category">
        {[{ id: '', name: 'All' }, ...categories].map((category) => (
          <button
            key={category.id}
            type="button"
            className="chip"
            aria-pressed={category.id === selectedId}
            onClick={() => changeFilter('categoryId', category.id)}
          >
            {category.name}
          </button>
        ))}
      </div>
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
      {isError && <p role="alert">Categories could not be loaded.</p>}
    </div>
  );
}
