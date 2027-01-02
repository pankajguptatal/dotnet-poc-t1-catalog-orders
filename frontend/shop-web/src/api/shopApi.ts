import { generatedApi } from './shopApi.generated';

/**
 * The API used by the app. The generated file knows which tag each endpoint belongs to, but not that
 * orders change stock, so those rules are added here. Never edit the generated file: codegen overwrites it.
 *
 * A mutation that gets an error response (such as 409) invalidates its tags too, so stock is also
 * reloaded after "not enough stock".
 */
export const shopApi = generatedApi.enhanceEndpoints({
  endpoints: {
    placeOrder: { invalidatesTags: ['Orders', 'Products'] },
    cancelOrder: { invalidatesTags: ['Orders', 'Products'] },
    createProduct: { invalidatesTags: ['Products', 'Categories'] }, // categories show a product count
  },
});

export const {
  useGetProductsQuery,
  useGetProductByIdQuery,
  useGetCategoriesQuery,
  useCreateProductMutation,
  usePlaceOrderMutation,
  useGetMyOrdersQuery,
  useGetOrderByIdQuery,
  useCancelOrderMutation,
} = shopApi;
