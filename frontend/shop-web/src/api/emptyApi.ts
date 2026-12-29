import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';

// The code generator adds the endpoints to this empty API (see openapi-config.json).
// The full address, because the tests run in Node, where a relative URL is not valid.
export const emptyApi = createApi({
  baseQuery: fetchBaseQuery({ baseUrl: window.location.origin }),
  endpoints: () => ({}),
});
