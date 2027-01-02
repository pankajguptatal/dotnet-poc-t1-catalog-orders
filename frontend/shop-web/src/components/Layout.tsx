import { Link, NavLink, Outlet } from 'react-router';
import { CartBadge } from '../features/cart/CartBadge';
import { Icon } from './Icon';
import { SearchBox } from './SearchBox';

export function Layout() {
  return (
    <>
      <header className="site-header">
        <div className="site-header-content">
          {/* <Link> changes the URL without reloading the page; <a href> would restart the whole app. */}
          <Link className="logo" to="/">
            Shop<span>Lite</span>
          </Link>
          <SearchBox />
          {/* <NavLink> is a <Link> that knows if its page is open; the CSS uses its aria-current. */}
          <nav className="site-nav" aria-label="Main">
            <NavLink to="/orders">
              <Icon name="orders" />
              My orders
            </NavLink>
            <NavLink to="/admin/products/new">
              <Icon name="plus" />
              New product
            </NavLink>
            <CartBadge />
          </nav>
        </div>
      </header>
      <main>
        <Outlet />
      </main>
      <footer className="site-footer">
        ShopLite, a training project. <a href="/images/products/CREDITS.md">Photo credits</a>
      </footer>
    </>
  );
}
