import { fireEvent, render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ProductImage } from './ProductImage';

// The photo and the icon are decoration without a role or name, so these tests look at the elements.
describe('ProductImage', () => {
  it('shows the icon when the product has no photo', () => {
    const { container } = render(<ProductImage imageUrl={null} categoryName="Books" />);

    expect(container.querySelector('img')).toBeNull();
    expect(container.querySelector('svg')).toBeInTheDocument();
  });

  it('shows the icon when the photo cannot be loaded, and tries again for a new address', () => {
    const { container, rerender } = render(<ProductImage imageUrl="/old.webp" categoryName="" />);

    fireEvent.error(container.querySelector('img')!);
    expect(container.querySelector('svg')).toBeInTheDocument();

    rerender(<ProductImage imageUrl="/new.webp" categoryName="" />);
    expect(container.querySelector('img')).toHaveAttribute('src', '/new.webp');
  });
});
