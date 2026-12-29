// Hand-written types matching the API's JSON. Wednesday (T2.13): replaced by generated ones.

export type StockStatus = 'InStock' | 'LowStock' | 'OutOfStock';

export type ProductSummary = {
  id: string;
  sku: string;
  name: string;
  price: number;
  stockQuantity: number;
  stockStatus: StockStatus;
  categoryId: string;
  categoryName: string;
  imageUrl: string | null;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

/** The three states of a request. A union makes "loading and failed at once" impossible to express. */
export type LoadState<T> =
  { status: 'loading' } | { status: 'error'; message: string } | { status: 'success'; data: T };
