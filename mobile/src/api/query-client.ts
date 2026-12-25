import { focusManager, QueryClient } from '@tanstack/react-query';
import { AppState, Platform } from 'react-native';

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

// A browser reports by itself that the user came back. A phone has to be told, and then old answers are refreshed.
if (Platform.OS !== 'web') {
  AppState.addEventListener('change', (state) => focusManager.setFocused(state === 'active'));
}
