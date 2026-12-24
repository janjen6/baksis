import * as SecureStore from 'expo-secure-store';

export type TokenStorage = {
  read(): Promise<string | null>;
  write(refreshToken: string): Promise<void>;
  clear(): Promise<void>;
};

const KEY = 'refreshToken';

/** Keeps the refresh token in the Keychain (iOS) or encrypted with the Keystore (Android). */
export const tokenStorage: TokenStorage = {
  read: () => SecureStore.getItemAsync(KEY),
  write: (refreshToken) =>
    SecureStore.setItemAsync(KEY, refreshToken, {
      // The token must not travel to another phone with a backup.
      keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
    }),
  clear: () => SecureStore.deleteItemAsync(KEY),
};
