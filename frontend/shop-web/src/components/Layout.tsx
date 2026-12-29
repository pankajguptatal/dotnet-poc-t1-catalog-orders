import { Link, Outlet } from 'react-router';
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
          {/* Wednesday (T2.14) shows the real count from the cart slice. */}
          <Link to="/cart">Cart (0)</Link>
        </nav>
      </header>
      <main>
        <Outlet />
      </main>
    </>
  );
}
