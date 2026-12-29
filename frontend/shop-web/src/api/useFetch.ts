import { useEffect, useState } from 'react';
import type { LoadState } from './types';

/**
 * Loads JSON from the API. Temporary: replaced by RTK Query hooks on Wednesday (T2.13).
 *
 * The result is stored together with the URL it belongs to. When the URL changes, the old result no
 * longer matches, so the hook reports "loading" straight away instead of showing outdated data.
 */
export function useFetch<T>(url: string): LoadState<T> {
  const [result, setResult] = useState<{ url: string; state: LoadState<T> } | null>(null);

  useEffect(() => {
    const controller = new AbortController(); // like CancellationTokenSource

    async function load() {
      try {
        const response = await fetch(url, { signal: controller.signal });

        // fetch only rejects when the network fails; a 404 or 500 still resolves, so check it ourselves.
        if (!response.ok) {
          const message = `The server could not complete the request (HTTP ${response.status}).`;
          setResult({ url, state: { status: 'error', message, httpStatus: response.status } });
          return;
        }

        const data = (await response.json()) as T;
        setResult({ url, state: { status: 'success', data } });
      } catch {
        if (!controller.signal.aborted) {
          setResult({ url, state: { status: 'error', message: 'Could not reach the server.' } });
        }
      }
    }

    void load();

    return () => controller.abort(); // cleanup, like Dispose(): cancel when the URL changes or the page closes
  }, [url]);

  return result?.url === url ? result.state : { status: 'loading' };
}
