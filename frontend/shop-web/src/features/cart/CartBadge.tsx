import { Link } from 'react-router';
import { useAppSelector } from '../../app/hooks';
import { selectCartCount } from './cartSlice';

export function CartBadge() {
  const count = useAppSelector(selectCartCount); // re-renders only when this number changes
  return <Link to="/cart">Cart ({count})</Link>;
}
