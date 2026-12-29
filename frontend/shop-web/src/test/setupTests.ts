import '@testing-library/jest-dom/vitest'; // adds toBeInTheDocument(), toBeDisabled()...
import { cleanup } from '@testing-library/react';
import { afterAll, afterEach, beforeAll } from 'vitest';
import { server } from './server';

// "error": a request without a handler fails the test, so no test can reach a real API by accident.
beforeAll(() => server.listen({ onUnhandledFrame: 'error' }));

afterEach(() => {
  cleanup(); // remove the rendered page
  server.resetHandlers(); // forget handlers added by one test
  localStorage.clear();
});

afterAll(() => server.close());
