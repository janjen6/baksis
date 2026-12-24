/** The API answered, but with an error. `status` is the HTTP status code. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    /** Validation messages by field name, for example `email`. */
    readonly fieldErrors: Record<string, string> = {},
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

/** There was no answer: no network, a wrong address, or the server is down. */
export class NetworkError extends Error {
  constructor() {
    super('Could not reach the server. Check your connection and try again.');
    this.name = 'NetworkError';
  }
}

/** The text to show to the user. Unexpected errors get a general text, because their details do not help. */
export function toUserMessage(error: unknown): string {
  return error instanceof ApiError || error instanceof NetworkError
    ? error.message
    : 'Something went wrong. Try again.';
}
