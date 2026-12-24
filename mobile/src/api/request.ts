import { i18n } from '@/i18n';

import { ApiError, NetworkError } from './api-error';
import { getApiUrl } from './config';

const TIMEOUT_MS = 15_000;

export type RequestOptions = {
  method?: 'GET' | 'POST' | 'PATCH';
  body?: unknown;
  accessToken?: string;
};

/** Sends one request to the API. Returns the JSON body, or undefined when the answer has none. */
export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, accessToken } = options;

  const headers: Record<string, string> = {
    Accept: 'application/json',
    // The API answers, and writes emails, in this language.
    'Accept-Language': i18n.language,
  };
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }
  if (accessToken) {
    headers.Authorization = `Bearer ${accessToken}`;
  }

  const url = `${getApiUrl()}/api/v1${path}`;
  const { response, text } = await send(url, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  if (!response.ok) {
    throw toApiError(response.status, text);
  }
  return (text ? JSON.parse(text) : undefined) as T;
}

async function send(url: string, init: RequestInit) {
  const timeout = new AbortController();
  const timer = setTimeout(() => timeout.abort(), TIMEOUT_MS);
  try {
    const response = await fetch(url, { ...init, signal: timeout.signal });
    return { response, text: await response.text() };
  } catch {
    // fetch fails only when there is no answer. An error status such as 400 is a normal answer.
    throw new NetworkError();
  } finally {
    clearTimeout(timer);
  }
}

// The API describes errors as Problem Details (RFC 9457), with `errors` for validation.
type ProblemDetails = { detail?: string; errors?: Record<string, string[]> };

function toApiError(status: number, text: string): ApiError {
  const problem = parseProblem(text);

  const fieldErrors: Record<string, string> = {};
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    if (messages[0]) {
      // The API says `DisplayName`, the app says `displayName`.
      fieldErrors[field.charAt(0).toLowerCase() + field.slice(1)] = messages[0];
    }
  }

  const fallback = i18n.t(problem.errors ? 'checkFields' : 'somethingWrong');
  return new ApiError(status, problem.detail ?? fallback, fieldErrors);
}

function parseProblem(text: string): ProblemDetails {
  try {
    return (JSON.parse(text) as ProblemDetails | null) ?? {};
  } catch {
    // A proxy or a crash can answer with HTML or with nothing.
    return {};
  }
}
