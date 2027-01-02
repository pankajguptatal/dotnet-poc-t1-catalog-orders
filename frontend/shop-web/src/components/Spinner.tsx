export function Spinner() {
  // role="status" makes screen readers announce the text without stealing focus.
  return (
    <div className="message" role="status">
      <span className="spinner" />
      <span className="visually-hidden">Loading...</span>
    </div>
  );
}
