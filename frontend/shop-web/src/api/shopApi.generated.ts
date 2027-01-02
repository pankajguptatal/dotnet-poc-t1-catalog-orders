import { emptyApi as api } from './emptyApi';
export const addTagTypes = ['Products', 'Categories', 'Orders'] as const;
const injectedRtkApi = api
  .enhanceEndpoints({
    addTagTypes,
  })
  .injectEndpoints({
    endpoints: (build) => ({
      getProducts: build.query<GetProductsApiResponse, GetProductsApiArg>({
        query: (queryArg) => ({
          url: `/api/products`,
          params: {
            Search: queryArg.search,
            CategoryId: queryArg.categoryId,
            MinPrice: queryArg.minPrice,
            MaxPrice: queryArg.maxPrice,
            Sort: queryArg.sort,
            Page: queryArg.page,
            PageSize: queryArg.pageSize,
          },
        }),
        providesTags: ['Products'],
      }),
      createProduct: build.mutation<CreateProductApiResponse, CreateProductApiArg>({
        query: (queryArg) => ({
          url: `/api/products`,
          method: 'POST',
          body: queryArg.createProductRequest,
        }),
        invalidatesTags: ['Products'],
      }),
      getProductById: build.query<GetProductByIdApiResponse, GetProductByIdApiArg>({
        query: (queryArg) => ({
          url: `/api/products/${encodeURIComponent(String(queryArg.id))}`,
        }),
        providesTags: ['Products'],
      }),
      getCategories: build.query<GetCategoriesApiResponse, GetCategoriesApiArg>({
        query: () => ({ url: `/api/categories` }),
        providesTags: ['Categories'],
      }),
      placeOrder: build.mutation<PlaceOrderApiResponse, PlaceOrderApiArg>({
        query: (queryArg) => ({
          url: `/api/orders`,
          method: 'POST',
          body: queryArg.placeOrderRequest,
        }),
        invalidatesTags: ['Orders'],
      }),
      getMyOrders: build.query<GetMyOrdersApiResponse, GetMyOrdersApiArg>({
        query: (queryArg) => ({
          url: `/api/orders`,
          params: {
            page: queryArg.page,
            pageSize: queryArg.pageSize,
          },
        }),
        providesTags: ['Orders'],
      }),
      getOrderById: build.query<GetOrderByIdApiResponse, GetOrderByIdApiArg>({
        query: (queryArg) => ({
          url: `/api/orders/${encodeURIComponent(String(queryArg.id))}`,
        }),
        providesTags: ['Orders'],
      }),
      cancelOrder: build.mutation<CancelOrderApiResponse, CancelOrderApiArg>({
        query: (queryArg) => ({
          url: `/api/orders/${encodeURIComponent(String(queryArg.id))}/cancel`,
          method: 'POST',
        }),
        invalidatesTags: ['Orders'],
      }),
    }),
    overrideExisting: false,
  });
export { injectedRtkApi as generatedApi };
export type GetProductsApiResponse =
  /** status 200 200 OK with a page of products. An empty result is still 200 with items: []. */ PagedResultOfProductSummaryDto;
export type GetProductsApiArg = {
  /** Text to find in the product name or SKU (case-insensitive, partial match). */
  search?: string | null;
  /** Only products in this category. */
  categoryId?: string | null;
  /** Lowest price, inclusive. */
  minPrice?: number | null;
  /** Highest price, inclusive. */
  maxPrice?: number | null;
  /** One of All. Default: name. */
  sort?: string | null;
  /** 1-based page number. Default: 1. */
  page?: number | null;
  /** Items per page, 1 to Catalog:MaxPageSize. Default: Catalog:DefaultPageSize. */
  pageSize?: number | null;
};
export type CreateProductApiResponse =
  /** status 201 201 Created + Location header and the new product;
400 if the category doesn't exist; 409 if the SKU is already used. */ ProductDto;
export type CreateProductApiArg = {
  /** JSON body; already validated by ValidationFilter`1. */
  createProductRequest: CreateProductRequest;
};
export type GetProductByIdApiResponse = /** status 200 200 OK with a ProductDto, or 404 Not Found
(UseStatusCodePages turns the empty 404 into a ProblemDetails body). */ ProductDto;
export type GetProductByIdApiArg = {
  /** Product id from the URL. */
  id: string;
};
export type GetCategoriesApiResponse =
  /** status 200 200 OK with the list (an empty list if there are no categories, never 404). */ CategoryDto[];
export type GetCategoriesApiArg = void;
export type PlaceOrderApiResponse = /** status 201 Created */ OrderDto;
export type PlaceOrderApiArg = {
  placeOrderRequest: PlaceOrderRequest;
};
export type GetMyOrdersApiResponse = /** status 200 Success */ PagedResultOfOrderSummaryDto;
export type GetMyOrdersApiArg = {
  /** 1-based page number (default 1). */
  page?: number | null;
  /** Orders per page (default 10, max 50). */
  pageSize?: number | null;
};
export type GetOrderByIdApiResponse = /** status 200 Success */ OrderDto;
export type GetOrderByIdApiArg = {
  /** Order id from the route (property name must match the {id} route parameter). */
  id: string;
};
export type CancelOrderApiResponse = /** status 200 Success */ OrderDto;
export type CancelOrderApiArg = {
  id: string;
};
export type StockStatus = 'InStock' | 'LowStock' | 'OutOfStock';
export type ProductSummaryDto = {
  /** Product id (link to the detail page). */
  id: string;
  /** Unique product code. */
  sku: string;
  /** Product name. */
  name: string;
  /** Price in INR. */
  price: number;
  /** Units available. */
  stockQuantity: number;
  /** InStock, LowStock or OutOfStock (as a string). */
  stockStatus: StockStatus;
  /** Category id. */
  categoryId: string;
  /** Category name, shown on the card. */
  categoryName: string;
  /** Optional image link. */
  imageUrl?: string | null;
};
export type PagedResultOfProductSummaryDto = {
  items: ProductSummaryDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};
export type ProblemDetails = {
  type?: string | null;
  title?: string | null;
  status?: number | null;
  detail?: string | null;
  instance?: string | null;
  [key: string]: any | null;
};
export type HttpValidationProblemDetails = ProblemDetails & {
  errors?: {
    [key: string]: string[];
  };
  [key: string]: any | null;
};
export type CategoryRefDto = {
  /** Category id. */
  id: string;
  /** Category name, e.g. "Electronics". */
  name: string;
};
export type ProductDto = {
  /** Product id. */
  id: string;
  /** Unique product code, upper-case. */
  sku: string;
  /** Product name. */
  name: string;
  /** Optional longer description. */
  description?: string | null;
  /** Price in INR, tax included, 2 decimals. */
  price: number;
  /** Units available right now. */
  stockQuantity: number;
  /** InStock, LowStock (1–5 left) or OutOfStock. Serialized as a string. */
  stockStatus: StockStatus;
  /** The product's category. */
  category: CategoryRefDto;
  /** Optional image link. */
  imageUrl?: string | null;
};
export type CreateProductRequest = {
  /** 3–32 letters, digits or dashes. Stored upper-case. Must be unique. */
  sku: string;
  /** 2–100 characters. */
  name: string;
  /** Optional. */
  description?: string | null;
  /** Greater than 0, at most 10,00,000, max 2 decimal places. */
  price: number;
  /** 0 to 100,000. */
  stockQuantity: number;
  /** Must be an existing category. */
  categoryId: string;
  /** Optional absolute http(s) URL, max 500 characters. */
  imageUrl?: string | null;
};
export type CategoryDto = {
  /** Category id. Use it as categoryId when filtering products. */
  id: string;
  /** Category name. */
  name: string;
  /** Number of active (not soft-deleted) products in the category. */
  productCount: number;
};
export type OrderStatus = 'Pending' | 'Confirmed' | 'Shipped' | 'Delivered' | 'Cancelled';
export type OrderItemDto = {
  /** The product ordered. */
  productId: string;
  /** Product code at purchase time. */
  sku: string;
  /** Product name at purchase time. */
  productName: string;
  /** Price per unit paid (INR). */
  unitPrice: number;
  /** Units ordered. */
  quantity: number;
  /** UnitPrice × Quantity. */
  lineTotal: number;
};
export type OrderDto = {
  /** Order id (used in URLs). */
  id: string;
  /** Human-readable number, e.g. SL-20261224-7F3A9C. */
  orderNumber: string;
  /** Pending, Confirmed, Shipped, Delivered or Cancelled (as a string). */
  status: OrderStatus;
  /** The order lines. */
  items: OrderItemDto[];
  /** Sum of line totals (INR). */
  totalAmount: number;
  /** When it was placed (UTC). */
  createdAt: string;
};
export type PlaceOrderLineRequest = {
  /** The product to buy. */
  productId: string;
  /** Units, 1 to 100. */
  quantity: number;
};
export type PlaceOrderRequest = {
  /** 1 to 20 lines. Duplicate product ids are merged by the server. */
  items: PlaceOrderLineRequest[];
};
export type OrderSummaryDto = {
  /** Order id (link to the detail page). */
  id: string;
  /** Human-readable number. */
  orderNumber: string;
  /** Current status. */
  status: OrderStatus;
  /** Number of lines in the order. */
  itemCount: number;
  /** Order total (INR). */
  totalAmount: number;
  /** When it was placed (UTC). */
  createdAt: string;
};
export type PagedResultOfOrderSummaryDto = {
  items: OrderSummaryDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};
export const {
  useGetProductsQuery,
  useCreateProductMutation,
  useGetProductByIdQuery,
  useGetCategoriesQuery,
  usePlaceOrderMutation,
  useGetMyOrdersQuery,
  useGetOrderByIdQuery,
  useCancelOrderMutation,
} = injectedRtkApi;
