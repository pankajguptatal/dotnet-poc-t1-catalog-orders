import { NavLink } from 'react-router';
import { useAppSelector } from '../../app/hooks';
import { Icon } from '../../components/Icon';
import { selectCartCount } from './cartSlice';

export function CartBadge() {
  const count = useAppSelector(selectCartCount); // re-renders only when this number changes

  return (
    <NavLink to="/cart" aria-label={`Cart (${count})`}>
      <Icon name="cart" />
      Cart
      {/* The key makes a new element for each count, which plays the "pop" animation again. */}
      {count > 0 && (
        <span key={count} className="cart-count">
          {count}
        </span>
      )}
    </NavLink>
  );
}
