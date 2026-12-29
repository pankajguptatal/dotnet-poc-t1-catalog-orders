export function Spinner() {
  // role="status" makes screen readers announce the text without stealing focus.
  return (
    <p className="message" role="status">
      Loading...
    </p>
  );
}
