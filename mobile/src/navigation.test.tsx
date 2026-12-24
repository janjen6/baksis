import { fireEvent, screen } from '@testing-library/react-native';
import { renderRouter } from 'expo-router/testing-library';
import * as SecureStore from 'expo-secure-store';

jest.mock('expo-secure-store', () => ({
  getItemAsync: jest.fn(),
  setItemAsync: jest.fn(async () => {}),
  deleteItemAsync: jest.fn(async () => {}),
}));

const answers: Record<string, [status: number, body: unknown]> = {
  '/auth/refresh': [200, { accessToken: 'a', accessTokenExpiresAt: '', refreshToken: 'r2' }],
  '/auth/logout': [204, null],
  '/users/me': [200, { id: '1', email: 'ana@example.com', displayName: 'Ana', role: 'User' }],
};

beforeEach(() => {
  process.env.EXPO_PUBLIC_API_URL = 'http://api.test';
  globalThis.fetch = jest.fn(async (url: string) => {
    const [status, body] = answers[url.replace(/^.*\/api\/v1/, '')]!;
    return { ok: true, status, text: async () => (body ? JSON.stringify(body) : '') };
  }) as unknown as typeof fetch;
});

test('without a saved token the app opens the welcome screen, also from a link to the profile', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue(null);

  await renderRouter('./src/app', { initialUrl: '/profile' });

  expect(await screen.findByRole('button', { name: 'Create account' })).toBeOnTheScreen();
  expect(screen).toHavePathname('/welcome');
});

test('with a saved token the app opens the home screen, and signing out leads to the welcome screen', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue('r1');

  await renderRouter('./src/app', { initialUrl: '/' });
  expect(await screen.findByText('Hi, Ana')).toBeOnTheScreen();

  await fireEvent.press(screen.getByRole('button', { name: /^Profile/ }));
  await fireEvent.press(await screen.findByRole('button', { name: 'Sign out' }));

  expect(await screen.findByRole('button', { name: 'Create account' })).toBeOnTheScreen();
  expect(SecureStore.deleteItemAsync).toHaveBeenCalledWith('refreshToken');
});
