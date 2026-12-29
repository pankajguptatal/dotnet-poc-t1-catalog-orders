import { Route, Routes } from 'react-router';
import { Layout } from './components/Layout';
import { NotFoundPage } from './components/NotFoundPage';
import { CartPage } from './features/cart/CartPage';
import { CheckoutPage } from './features/orders/CheckoutPage';
import { MyOrdersPage } from './features/orders/MyOrdersPage';
import { OrderConfirmationPage } from './features/orders/OrderConfirmationPage';
import { OrderDetailPage } from './features/orders/OrderDetailPage';
import { ProductDetailPage } from './features/products/ProductDetailPage';
import { ProductForm } from './features/products/ProductForm';
import { ProductListPage } from './features/products/ProductListPage';

export function App() {
  return (
    <Routes>
      {/* A layout route: it has no path of its own. The matching child renders in Layout's <Outlet />. */}
      <Route element={<Layout />}>
        <Route index element={<ProductListPage />} />
        <Route path="products/:id" element={<ProductDetailPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="checkout" element={<CheckoutPage />} />
        <Route path="orders" element={<MyOrdersPage />} />
        <Route path="orders/:id" element={<OrderDetailPage />} />
        <Route path="orders/:id/confirmation" element={<OrderConfirmationPage />} />
        <Route path="admin/products/new" element={<ProductForm />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
