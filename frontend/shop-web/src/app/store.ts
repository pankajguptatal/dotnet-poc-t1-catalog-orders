import { combineReducers, configureStore } from '@reduxjs/toolkit';
import { shopApi } from '../api/shopApi';
import { cartReducer } from '../features/cart/cartSlice';

const rootReducer = combineReducers({
  cart: cartReducer, // client state: exists only in this browser
  [shopApi.reducerPath]: shopApi.reducer, // server state: a cache managed by RTK Query
});

export type RootState = ReturnType<typeof rootReducer>;

/** A function, not a single exported store, so each test can create its own. */
export function createStore(preloadedState?: Partial<RootState>) {
  return configureStore({
    reducer: rootReducer,
    // RTK Query's middleware sends the requests, removes unused cache and handles tag invalidation.
    middleware: (getDefaultMiddleware) => getDefaultMiddleware().concat(shopApi.middleware),
    preloadedState,
  });
}

export type AppStore = ReturnType<typeof createStore>;
export type AppDispatch = AppStore['dispatch'];
