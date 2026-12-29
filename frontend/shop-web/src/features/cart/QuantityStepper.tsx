import { useAppDispatch } from '../../app/hooks';
import { Icon } from '../../components/Icon';
import { getMaxQuantity, quantityChanged, type CartItem } from './cartSlice';

/** − and + buttons. They can only give valid numbers: no empty box, letters or -5 to handle. */
export function QuantityStepper({ item }: { item: CartItem }) {
  const dispatch = useAppDispatch();
  const { productId, name, quantity } = item;
  const maxQuantity = getMaxQuantity(item.stockQuantity);

  // If the stock dropped below the quantity, one click on − goes straight to what is available.
  const lower = Math.min(quantity - 1, maxQuantity);

  return (
    <div className="stepper">
      <button
        type="button"
        aria-label={`Fewer: ${name}`}
        disabled={lower < 1}
        onClick={() => dispatch(quantityChanged({ productId, quantity: lower }))}
      >
        <Icon name="minus" size={16} />
      </button>
      <output aria-label={`Quantity of ${name}`}>{quantity}</output>
      <button
        type="button"
        aria-label={`More: ${name}`}
        disabled={quantity >= maxQuantity}
        onClick={() => dispatch(quantityChanged({ productId, quantity: quantity + 1 }))}
      >
        <Icon name="plus" size={16} />
      </button>
    </div>
  );
}
