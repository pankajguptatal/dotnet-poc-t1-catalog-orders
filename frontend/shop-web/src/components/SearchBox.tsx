import { useState, type FormEvent } from 'react';

type SearchBoxProps = {
  onSearch: (term: string) => void;
};

export function SearchBox({ onSearch }: SearchBoxProps) {
  // Controlled input: the text lives in React state, and the input only displays it.
  const [term, setTerm] = useState('');

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); // stop the browser's full-page form post
    onSearch(term.trim());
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
        onChange={(event) => setTerm(event.target.value)}
        placeholder="Mouse, keyboard..."
      />
      <button type="submit">Search</button>
    </form>
  );
}
