import type { TokenStorage } from './token-storage';

let current: string | null = null;

/**
 * The browser is only a preview during development. It has no secure storage, and any script on the page
 * can read localStorage, so the token stays in memory and a page reload signs you out.
 */
export const tokenStorage: TokenStorage = {
  read: async () => current,
  write: async (refreshToken) => {
    current = refreshToken;
  },
  clear: async () => {
    current = null;
  },
};
