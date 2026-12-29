import type { PagedResult, ProductSummary } from './types';

/** GET /api/products. Temporary: replaced by an RTK Query hook on Wednesday (T2.13). */
export async function getProducts(
  search: string,
  signal: AbortSignal,
): Promise<PagedResult<ProductSummary>> {
  const query = new URLSearchParams();
  if (search) {
    query.set('search', search); // URLSearchParams also escapes special characters
  }

  const response = await fetch(`/api/products?${query}`, { signal });

  // fetch only rejects when the network fails; a 400 or 500 still resolves, so check it ourselves.
  if (!response.ok) {
    throw new Error(`Could not load products (HTTP ${response.status}).`);
  }

  return response.json();
}
