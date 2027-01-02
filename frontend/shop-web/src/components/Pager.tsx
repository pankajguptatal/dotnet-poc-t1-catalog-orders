import { Link, useSearchParams } from 'react-router';

type PagerProps = {
  page: number;
  totalPages: number;
};

export function Pager({ page, totalPages }: PagerProps) {
  const [searchParams] = useSearchParams();

  function linkTo(targetPage: number) {
    const params = new URLSearchParams(searchParams); // a copy, so search and filters are kept
    params.set('page', String(targetPage));
    return `?${params}`;
  }

  return (
    <nav className="pager" aria-label="Pages">
      {page > 1 ? (
        <Link to={linkTo(page - 1)}>Previous</Link>
      ) : (
        <span className="pager-disabled">Previous</span>
      )}
      <span>
        Page {page} of {totalPages}
      </span>
      {page < totalPages ? (
        <Link to={linkTo(page + 1)}>Next</Link>
      ) : (
        <span className="pager-disabled">Next</span>
      )}
    </nav>
  );
}
