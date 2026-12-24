import Constants from 'expo-constants';

const API_PORT = 5117;

/**
 * The address of the API. On a phone, `localhost` is the phone itself, so in development the app uses
 * the address of the computer that serves it. Set EXPO_PUBLIC_API_URL to use another address.
 */
export function getApiUrl(): string {
  const configured = process.env.EXPO_PUBLIC_API_URL;
  if (configured) {
    return configured.replace(/\/+$/, '');
  }

  // The browser preview has no hostUri, but there the page itself comes from the same computer.
  const devServer = Constants.expoConfig?.hostUri ?? globalThis.location?.host;
  if (__DEV__ && devServer) {
    return `http://${devServer.replace(/[:/].*$/, '')}:${API_PORT}`;
  }

  throw new Error('Set EXPO_PUBLIC_API_URL to the address of the API.');
}
