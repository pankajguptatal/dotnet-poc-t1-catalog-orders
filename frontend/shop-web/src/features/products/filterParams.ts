/** The filters kept in the URL, with the same names as the API's query parameters. */
export type ProductFilterName = 'search' | 'categoryId' | 'sort';

/** Returns a copy of the URL parameters with one filter changed, starting again at page 1. */
export function withFilter(
  current: URLSearchParams,
  name: ProductFilterName,
  value: string,
): URLSearchParams {
  const params = new URLSearchParams(current);
  if (value) {
    params.set(name, value);
  } else {
    params.delete(name); // keeps the URL short: no "?search=&sort="
  }
  params.delete('page'); // page 7 of the old results means nothing in the new ones
  return params;
}

/** Builds the API address from the page's URL. Unknown parameters are ignored. */
export function toProductsUrl(searchParams: URLSearchParams): string {
  const query = new URLSearchParams();
  for (const name of ['search', 'categoryId', 'sort']) {
    const value = searchParams.get(name);
    if (value) {
      query.set(name, value);
    }
  }

  // Anyone can edit the URL, so "?page=abc" or "?page=-1" falls back to page 1.
  const page = Number(searchParams.get('page'));
  if (Number.isInteger(page) && page > 1) {
    query.set('page', String(page));
  }

  return `/api/products?${query}`;
}
