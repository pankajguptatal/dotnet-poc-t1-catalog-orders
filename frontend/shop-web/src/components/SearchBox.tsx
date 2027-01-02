import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import { withFilter } from '../features/products/filterParams';
import { Icon } from './Icon';

const DEBOUNCE_MS = 300;

export function SearchBox() {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const urlSearch = searchParams.get('search') ?? '';

  // What is typed now. The URL follows it a moment later, so we don't call the API on every key press.
  const [term, setTerm] = useState(urlSearch);
  const [lastUrlSearch, setLastUrlSearch] = useState(urlSearch);
  const timer = useRef<number | undefined>(undefined);

  // The URL changed (Back button, logo, our own search): show its value in the box.
  // Comparing trimmed text keeps a space the user has just typed, as in "gel " before "pen".
  if (urlSearch !== lastUrlSearch) {
    setLastUrlSearch(urlSearch);
    if (term.trim() !== urlSearch) {
      setTerm(urlSearch);
    }
  }

  // Opening another page cancels a waiting search; otherwise it would pull the user back to the list.
  useEffect(() => {
    return () => window.clearTimeout(timer.current);
  }, [location.key]);

  function search(text: string) {
    window.clearTimeout(timer.current);
    const newSearch = text.trim();
    if (newSearch === urlSearch) {
      return;
    }

    // On the product list keep the other filters; from any other page start a new list.
    const current = location.pathname === '/' ? searchParams : new URLSearchParams();
    const params = withFilter(current, 'search', newSearch);

    // Refining a search replaces the history entry, so Back doesn't step through every word typed.
    void navigate(`/?${params}`, { replace: urlSearch !== '' });
  }

  function handleChange(text: string) {
    setTerm(text);
    window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => search(text), DEBOUNCE_MS);
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); // stop the browser's full-page form post
    search(term); // Enter or the button: search now, don't wait
  }

  return (
    <form className="search-box" role="search" onSubmit={handleSubmit}>
      <label className="visually-hidden" htmlFor="search">
        Search products
      </label>
      <input
        id="search"
        type="search"
        value={term}
        onChange={(event) => handleChange(event.target.value)}
        placeholder="Search for a mouse, a book, a lamp..."
      />
      <button type="submit" aria-label="Search">
        <Icon name="search" />
      </button>
    </form>
  );
}
