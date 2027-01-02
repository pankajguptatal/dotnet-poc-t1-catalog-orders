import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { Provider } from 'react-redux';
import { BrowserRouter } from 'react-router';
import { App } from './App';
import { createStore } from './app/store';
import { loadCart, saveCart } from './features/cart/cartStorage';
import './index.css';

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('Missing <div id="root"> in index.html');
}

const store = createStore({ cart: loadCart() });

// Runs after every action, including RTK Query's own, so only write when the cart really changed.
let savedCart = store.getState().cart;
store.subscribe(() => {
  const { cart } = store.getState();
  if (cart !== savedCart) {
    savedCart = cart;
    saveCart(cart);
  }
});

createRoot(rootElement).render(
  <StrictMode>
    <Provider store={store}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </Provider>
  </StrictMode>,
);
