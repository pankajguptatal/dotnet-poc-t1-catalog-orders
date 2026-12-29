import type { ReactNode } from 'react';

/** For a request that worked but returned nothing. Children can say what to do next. */
export function EmptyMessage({ children }: { children: ReactNode }) {
  return <div className="message">{children}</div>;
}
