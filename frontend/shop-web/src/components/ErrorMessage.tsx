export function ErrorMessage({ message }: { message: string }) {
  // role="alert" makes screen readers announce the error immediately.
  return (
    <p className="message message-error" role="alert">
      {message}
    </p>
  );
}
