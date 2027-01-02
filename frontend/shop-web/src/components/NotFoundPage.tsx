import { Link } from 'react-router';
import { EmptyMessage } from './EmptyMessage';

export function NotFoundPage({ title = 'Page not found' }: { title?: string }) {
  return (
    <EmptyMessage>
      <h1>{title}</h1>
      <Link className="button" to="/">
        See all products
      </Link>
    </EmptyMessage>
  );
}
