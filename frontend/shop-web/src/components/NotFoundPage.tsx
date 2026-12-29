import { Link } from 'react-router';

export function NotFoundPage({ title = 'Page not found' }: { title?: string }) {
  return (
    <div className="message">
      <h1>{title}</h1>
      <Link to="/">See all products</Link>
    </div>
  );
}
