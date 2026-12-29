import { useState } from 'react';
import { Layout } from './components/Layout';
import { ProductListPage } from './features/products/ProductListPage';

export function App() {
  // The header sets the search and the page reads it, so the state lives in their common parent.
  // Tuesday (T2.09): this moves into the URL (?search=).
  const [search, setSearch] = useState('');

  return (
    <Layout onSearch={setSearch}>
      {/* A new key makes React mount a fresh page, so each new search starts in the "loading" state. */}
      <ProductListPage key={search} search={search} />
    </Layout>
  );
}
