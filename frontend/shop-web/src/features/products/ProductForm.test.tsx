import { screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { expect, it } from 'vitest';
import { App } from '../../App';
import { renderWithProviders } from '../../test/renderWithProviders';
import { server } from '../../test/server';

it("shows the server's validation message next to its field", async () => {
  server.use(
    http.post('*/api/products', () =>
      HttpResponse.json(
        { status: 400, errors: { sku: ['SKU must be 3-32 characters.'] } },
        { status: 400 },
      ),
    ),
  );
  const { user } = renderWithProviders(<App />, { route: '/admin/products/new' });
  await screen.findByRole('option', { name: 'Electronics' });

  await user.type(screen.getByLabelText('SKU'), 'a');
  await user.type(screen.getByLabelText('Name'), 'Desk Lamp');
  await user.type(screen.getByLabelText('Price (₹)'), '499');
  await user.type(screen.getByLabelText('Stock quantity'), '3');
  await user.selectOptions(screen.getByLabelText('Category'), 'Electronics');
  await user.click(screen.getByRole('button', { name: 'Create product' }));

  // The description is what a screen reader says after the field's name.
  expect(await screen.findByText('SKU must be 3-32 characters.')).toBeInTheDocument();
  expect(screen.getByLabelText('SKU')).toHaveAccessibleDescription('SKU must be 3-32 characters.');
  expect(screen.getByLabelText('SKU')).toHaveValue('a'); // the user's text is kept
});
