import { Route, Routes } from 'react-router';
import { ComingSoon } from './components/ComingSoon';
import { Layout } from './components/Layout';
import { NotFoundPage } from './components/NotFoundPage';
import { ProductDetailPage } from './features/products/ProductDetailPage';
import { ProductListPage } from './features/products/ProductListPage';

export function App() {
  return (
    <Routes>
      {/* A layout route: it has no path of its own. The matching child renders in Layout's <Outlet />. */}
      <Route element={<Layout />}>
        <Route index element={<ProductListPage />} />
        <Route path="products/:id" element={<ProductDetailPage />} />
        <Route path="cart" element={<ComingSoon title="Cart" />} />
        <Route path="checkout" element={<ComingSoon title="Checkout" />} />
        <Route path="orders" element={<ComingSoon title="My orders" />} />
        <Route path="orders/:id" element={<ComingSoon title="Order details" />} />
        <Route path="admin/products/new" element={<ComingSoon title="New product" />} />
        <Route path="admin/products/:id/edit" element={<ComingSoon title="Edit product" />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
