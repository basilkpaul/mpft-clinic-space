/** RFC 9457 problem details as returned by the API. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly problem: ProblemDetails;

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}`);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
  }

  /** Field errors keyed by camelCase property name (validation failures only). */
  get fieldErrors(): Record<string, string[]> {
    return this.problem.errors ?? {};
  }
}

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE';

/**
 * Thin fetch wrapper: sends the auth cookie (same origin), the anti-forgery header the API
 * requires on state-changing calls, and turns non-2xx responses into ApiError.
 */
export async function api<T>(path: string, options: { method?: Method; body?: unknown; signal?: AbortSignal } = {}): Promise<T> {
  const { method = 'GET', body, signal } = options;
  const headers: Record<string, string> = { Accept: 'application/json' };

  if (method !== 'GET') {
    headers['X-Requested-With'] = 'XMLHttpRequest';
  }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }

  let response: Response;
  try {
    response = await fetch(path, {
      method,
      headers,
      credentials: 'same-origin',
      body: body === undefined ? undefined : JSON.stringify(body),
      signal,
    });
  } catch (error) {
    if ((error as Error).name === 'AbortError') throw error;
    throw new ApiError(0, {
      title: 'Network error',
      detail: 'We could not reach the server. Check your connection and try again.',
    });
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const isJson = response.headers.get('content-type')?.includes('json') ?? false;
  const payload: unknown = isJson ? await response.json() : undefined;

  if (!response.ok) {
    const problem = (payload as ProblemDetails | undefined) ?? {};
    if (response.status === 429) {
      problem.detail ??= 'Too many attempts. Please wait a minute and try again.';
    }
    throw new ApiError(response.status, problem);
  }

  return payload as T;
}

export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  if (error instanceof Error) return error.message;
  return 'Something went wrong. Please try again.';
}
