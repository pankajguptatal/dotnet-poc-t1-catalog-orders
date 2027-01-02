import { screen, waitFor } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { expect, it } from 'vitest';
import { App } from '../App';
import { renderWithProviders } from '../test/renderWithProviders';
import { server } from '../test/server';

it('waits until typing stops, then searches once', async () => {
  const searches: (string | null)[] = [];
  server.use(
    http.get('*/api/products', ({ request }) => {
      searches.push(new URL(request.url).searchParams.get('Search'));
      return HttpResponse.json({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 });
    }),
  );
  const { user } = renderWithProviders(<App />);
  await screen.findByText('No products found.');

  await user.type(screen.getByRole('searchbox', { name: 'Search products' }), 'mouse');

  expect(await screen.findByRole('heading', { name: 'Results for "mouse"' })).toBeInTheDocument();
  // null is the first load of the page. No "m", "mo", "mou"...
  await waitFor(() => expect(searches).toEqual([null, 'mouse']));
});
