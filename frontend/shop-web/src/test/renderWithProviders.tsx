import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactElement } from 'react';
import { Provider } from 'react-redux';
import { MemoryRouter } from 'react-router';
import { createStore } from '../app/store';
import type { CartItem } from '../features/cart/cartSlice';

type Options = {
  route?: string;
  cartItems?: CartItem[];
};

/** Renders with everything main.tsx provides, but a new store each time, so tests can't affect each other. */
export function renderWithProviders(
  ui: ReactElement,
  { route = '/', cartItems = [] }: Options = {},
) {
  const store = createStore({ cart: { items: cartItems } });

  render(
    <Provider store={store}>
      {/* MemoryRouter keeps the URL in memory: there is no address bar in a test. */}
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </Provider>,
  );

  return { store, user: userEvent.setup() };
}
