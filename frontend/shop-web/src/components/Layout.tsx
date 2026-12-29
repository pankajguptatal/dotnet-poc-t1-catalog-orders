import type { ReactNode } from 'react';
import { SearchBox } from './SearchBox';

type LayoutProps = {
  onSearch: (term: string) => void;
  children: ReactNode; // whatever is placed between <Layout> and </Layout>
};

export function Layout({ onSearch, children }: LayoutProps) {
  return (
    <>
      <header className="site-header">
        <a className="logo" href="/">
          ShopLite
        </a>
        <SearchBox onSearch={onSearch} />
        {/* Placeholder: Wednesday (T2.14) shows the real count from the cart slice. */}
        <span className="cart-badge">Cart (0)</span>
      </header>
      <main>{children}</main>
    </>
  );
}
