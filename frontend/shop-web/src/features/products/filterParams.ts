import type { GetProductsApiArg } from '../../api/shopApi.generated';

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

/** Turns the page's URL into the arguments of the products query. Unknown parameters are ignored. */
export function toProductsQuery(searchParams: URLSearchParams): GetProductsApiArg {
  // Anyone can edit the URL, so "?page=abc" or "?page=-1" falls back to page 1.
  const page = Number(searchParams.get('page'));

  // undefined values are not sent. "||" and not "??", so an empty "?search=" counts as missing too.
  return {
    search: searchParams.get('search') || undefined,
    categoryId: searchParams.get('categoryId') || undefined,
    sort: searchParams.get('sort') || undefined,
    page: Number.isInteger(page) && page > 1 ? page : undefined,
  };
}
