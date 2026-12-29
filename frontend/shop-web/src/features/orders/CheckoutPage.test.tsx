import { screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { App } from '../../App';
import type { OrderDto } from '../../api/shopApi.generated';
import { renderWithProviders } from '../../test/renderWithProviders';
import { server } from '../../test/server';
import { mouse, mouseInCart } from '../../test/testData';

describe('Checkout', () => {
  it('names the product and the available quantity when stock is short (409)', async () => {
    server.use(
      http.post('*/api/orders', () =>
        HttpResponse.json(
          {
            title: 'Insufficient stock',
            status: 409,
            code: 'insufficient_stock',
            shortages: [{ productId: mouse.id, requested: 5, available: 3 }],
          },
          { status: 409 },
        ),
      ),
    );
    const { user } = renderWithProviders(<App />, { route: '/checkout', cartItems: [mouseInCart] });

    await user.click(screen.getByRole('button', { name: 'Place order' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Wireless Mouse: you asked for 5, 3 available',
    );
    expect(screen.getByRole('link', { name: 'Cart (5)' })).toBeInTheDocument(); // nothing was lost
  });

  it('sends no prices, clears the cart and shows the order number', async () => {
    const order: OrderDto = {
      id: 'order-1',
      orderNumber: 'SL-20261231-ABC123',
      status: 'Pending',
      items: [],
      totalAmount: 6495,
      createdAt: '2026-12-31T06:30:00Z',
    };
    let sentBody: unknown;
    server.use(
      http.post('*/api/orders', async ({ request }) => {
        sentBody = await request.json();
        return HttpResponse.json(order, { status: 201 });
      }),
      http.get('*/api/orders/order-1', () => HttpResponse.json(order)),
    );
    const { user } = renderWithProviders(<App />, { route: '/checkout', cartItems: [mouseInCart] });

    await user.click(screen.getByRole('button', { name: 'Place order' }));

    expect(await screen.findByText('SL-20261231-ABC123')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Cart (0)' })).toBeInTheDocument();
    expect(sentBody).toEqual({ items: [{ productId: mouse.id, quantity: 5 }] });
  });
});
