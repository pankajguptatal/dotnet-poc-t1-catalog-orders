import { Link, Outlet } from 'react-router';
import { CartBadge } from '../features/cart/CartBadge';
import { SearchBox } from './SearchBox';

export function Layout() {
  return (
    <>
      <header className="site-header">
        {/* <Link> changes the URL without reloading the page; <a href> would restart the whole app. */}
        <Link className="logo" to="/">
          ShopLite
        </Link>
        <SearchBox />
        <nav className="site-nav">
          <Link to="/orders">My orders</Link>
          <Link to="/admin/products/new">New product</Link>
          <CartBadge />
        </nav>
      </header>
      <main>
        <Outlet />
      </main>
    </>
  );
}
