import { useSyncExternalStore } from 'react';

import { Session } from './session';
import { tokenStorage } from './token-storage';

/** The one session of the whole app. */
export const session = new Session(tokenStorage);

export function useSessionStatus() {
  return useSyncExternalStore(session.subscribe, session.getStatus);
}
