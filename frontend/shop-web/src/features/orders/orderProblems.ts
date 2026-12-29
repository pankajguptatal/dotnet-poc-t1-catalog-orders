import { getProblem, type ApiError } from '../../api/errors';

// Extra fields of the order errors. Written by hand: they are not in the OpenAPI document.
type StockShortage = { productId: string; requested: number; available: number };

/** The products in a 409 "insufficient_stock" answer; empty for any other result. */
export function getShortages(error: ApiError | undefined): StockShortage[] {
  const problem = getProblem(error);
  return problem?.code === 'insufficient_stock' ? (problem.shortages as StockShortage[]) : [];
}

/** The products in a 404 "products_not_found" answer; empty for any other result. */
export function getMissingProductIds(error: ApiError | undefined): string[] {
  const problem = getProblem(error);
  return problem?.code === 'products_not_found' ? (problem.missingProductIds as string[]) : [];
}
