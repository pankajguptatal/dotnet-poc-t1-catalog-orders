import { http, HttpResponse } from 'msw/http';
import { setupServer } from 'msw/node';
import type { CategoryDto, PagedResultOfProductSummaryDto } from '../api/shopApi.generated';
import { keyboard, mouse } from './testData';

/**
 * The pretend API: it answers real HTTP requests, so the components, RTK Query and fetch all run for real.
 * These are the default, successful answers. A test can replace one with server.use(...).
 */
export const server = setupServer(
  http.get('*/api/products', () =>
    HttpResponse.json<PagedResultOfProductSummaryDto>({
      items: [mouse, keyboard],
      page: 1,
      pageSize: 20,
      totalCount: 2,
      totalPages: 1,
    }),
  ),
  http.get('*/api/categories', () =>
    HttpResponse.json<CategoryDto[]>([{ id: 'cat-1', name: 'Electronics', productCount: 2 }]),
  ),
);
