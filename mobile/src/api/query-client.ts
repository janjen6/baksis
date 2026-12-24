import { QueryClient } from '@tanstack/react-query';

import { ApiError } from './api-error';

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // An answer counts as fresh for a minute, so opening another tab does not ask the API again.
      staleTime: 60_000,
      // Try again after a network error. An error answer from the API stays the same, so show it at once.
      retry: (failures, error) => !(error instanceof ApiError) && failures < 2,
    },
  },
});
