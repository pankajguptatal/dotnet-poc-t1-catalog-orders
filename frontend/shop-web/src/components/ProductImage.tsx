import { useState } from 'react';
import { Icon, type IconName } from './Icon';

const categoryIcons: Record<string, IconName | undefined> = {
  Electronics: 'electronics',
  Books: 'books',
  'Home & Kitchen': 'home',
  Sports: 'sports',
  Stationery: 'stationery',
};

type ProductImageProps = {
  imageUrl: string | null | undefined;
  categoryName: string | undefined;
};

/** The product's photo, or its category's icon when there is no photo or it can't be loaded. */
export function ProductImage({ imageUrl, categoryName = '' }: ProductImageProps) {
  // Remembers which address failed, not just "failed", so a new address is tried again.
  const [failedUrl, setFailedUrl] = useState<string | null>(null);

  if (!imageUrl || imageUrl === failedUrl) {
    return (
      <div className="product-image product-image-empty">
        <Icon name={categoryIcons[categoryName] ?? 'orders'} size={48} />
      </div>
    );
  }

  return (
    <img
      className="product-image"
      src={imageUrl}
      alt="" // empty on purpose: the product's name is always next to it
      loading="lazy" // photos further down load only when the user scrolls to them
      onError={() => setFailedUrl(imageUrl)}
    />
  );
}
