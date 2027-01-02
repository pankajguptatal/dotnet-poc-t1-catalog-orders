import type { SerializedError } from '@reduxjs/toolkit';
import type { FetchBaseQueryError } from '@reduxjs/toolkit/query';
import type { HttpValidationProblemDetails } from './shopApi.generated';

/** What an RTK Query hook returns as "error": an HTTP/network error, or an exception in our own code. */
export type ApiError = FetchBaseQueryError | SerializedError;

/** The HTTP status code, or undefined when the server was not reached. */
export function getHttpStatus(error: ApiError | undefined): number | undefined {
  return error && 'status' in error && typeof error.status === 'number' ? error.status : undefined;
}

/** The ProblemDetails body the API sends with every error, if there is one. */
export function getProblem(error: ApiError | undefined): HttpValidationProblemDetails | undefined {
  if (error && 'data' in error && typeof error.data === 'object' && error.data !== null) {
    return error.data as HttpValidationProblemDetails;
  }
  return undefined;
}

/** One sentence to show the user. */
export function getErrorMessage(error: ApiError): string {
  const problem = getProblem(error);
  if (problem?.detail || problem?.title) {
    return problem.detail || problem.title || '';
  }

  const status = getHttpStatus(error);
  return status === undefined
    ? 'Could not reach the server.'
    : `The server could not complete the request (HTTP ${status}).`;
}
