import { screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { App } from '../../App';
import { renderWithProviders } from '../../test/renderWithProviders';
import { server } from '../../test/server';

describe('Product list', () => {
  it('shows the products from the API', async () => {
    renderWithProviders(<App />);

    // findBy waits: the products are not there on the first render.
    expect(await screen.findByRole('link', { name: 'Wireless Mouse' })).toBeInTheDocument();
    expect(screen.getByText('₹1,299.00')).toBeInTheDocument();
    expect(screen.getByText('In stock')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mechanical Keyboard' })).toBeInTheDocument();
  });

  it('updates the cart badge when a product is added', async () => {
    const { user } = renderWithProviders(<App />);
    expect(screen.getByRole('link', { name: 'Cart (0)' })).toBeInTheDocument();

    await user.click(await screen.findByRole('button', { name: /add to cart.*wireless mouse/i }));

    expect(screen.getByRole('link', { name: 'Cart (1)' })).toBeInTheDocument();
  });

  it('disables the button of an out-of-stock product', async () => {
    renderWithProviders(<App />);

    expect(
      await screen.findByRole('button', { name: /out of stock.*mechanical keyboard/i }),
    ).toBeDisabled();
  });

  it('shows an error when the API fails', async () => {
    server.use(http.get('*/api/products', () => new HttpResponse(null, { status: 500 })));

    renderWithProviders(<App />);

    expect(await screen.findByRole('alert')).toHaveTextContent('HTTP 500');
  });
});
