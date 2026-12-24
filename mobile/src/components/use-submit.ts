import { useState } from 'react';

import { ApiError, NetworkError, toUserMessage } from '@/api/api-error';

/** Runs the action of a form, and remembers whether it is working and what went wrong. */
export function useSubmit(action: () => Promise<void>) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  const submit = async () => {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (caught) {
      setError(caught);
      if (!(caught instanceof ApiError || caught instanceof NetworkError)) {
        // The user sees a general text, so the developer must find the real reason in the log.
        console.error(caught);
      }
    }
    setBusy(false);
  };

  return {
    submit,
    clearError: () => setError(null),
    busy,
    message: error ? toUserMessage(error) : undefined,
    fieldErrors: error instanceof ApiError ? error.fieldErrors : {},
  };
}
