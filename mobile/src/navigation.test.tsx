import { act, fireEvent, screen } from '@testing-library/react-native';
import { useCameraPermissions } from 'expo-camera';
import { router } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';
import * as SecureStore from 'expo-secure-store';
import * as WebBrowser from 'expo-web-browser';
import jsQR from 'jsqr';
import type { TestInstance } from 'test-renderer';

jest.mock('expo-secure-store', () => ({
  getItemAsync: jest.fn(),
  setItemAsync: jest.fn(async () => {}),
  deleteItemAsync: jest.fn(async () => {}),
}));

jest.mock('expo-web-browser', () => ({
  openBrowserAsync: jest.fn(),
  WebBrowserResultType: { CANCEL: 'cancel' },
}));

jest.mock('expo-camera', () => ({
  CameraView: jest.requireActual('react-native').View,
  useCameraPermissions: jest.fn(),
}));

const answers: Record<string, [status: number, body: unknown]> = {
  '/auth/login': [401, { detail: 'Wrong email or password.' }],
  '/auth/forgot-password': [202, null],
  '/auth/reset-password': [204, null],
  '/auth/refresh': [200, { accessToken: 'a', accessTokenExpiresAt: '', refreshToken: 'r2' }],
  '/auth/logout': [204, null],
  '/users/me': [200, { id: '1', email: 'ana@example.com', displayName: 'Ana', role: 'User' }],
  '/users/me/qr': [200, { link: 'baksis://t/k7Qm2xPa' }],
  '/tip-codes/k7Qm2xPa': [200, { displayName: 'Marko', canReceiveTips: false }],
  '/receiver': [200, { status: 'NotStarted' }],
  '/receiver/onboarding': [200, { url: 'https://connect.stripe.test/form' }],
};

beforeEach(() => {
  process.env.EXPO_PUBLIC_API_URL = 'http://api.test';
  globalThis.fetch = jest.fn(async (url: string) => {
    const [status, body] = answers[url.replace(/^.*\/api\/v1/, '')]!;
    return { ok: status < 400, status, text: async () => (body ? JSON.stringify(body) : '') };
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

test('after a wrong password and a reset, the sign-in screen is clean and says that the password is changed', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue(null);
  const press = async (name: string) => fireEvent.press(await screen.findByRole('button', { name }));

  await renderRouter('./src/app', { initialUrl: '/sign-in' });
  await fireEvent.changeText(await screen.findByLabelText('Password'), 'a wrong one');
  await press('Sign in');
  expect(await screen.findByText('Wrong email or password.')).toBeOnTheScreen();

  await press('Forgot password?');
  await press('Send code');
  await press('Change password');

  expect(await screen.findByText('Your password is changed. Sign in with the new one.')).toBeOnTheScreen();
  expect(screen.queryByText('Wrong email or password.')).toBeNull();
  expect(screen.getByLabelText('Password')).toHaveDisplayValue('');
});

/** Paints the drawn squares on a white picture and reads it with a real decoder, as a phone would. */
function scan(picture: TestInstance) {
  const scale = 4;
  const [svg] = picture.queryAll((element) => element.type === 'RNSVGSvgView');
  const [path] = picture.queryAll((element) => element.type === 'RNSVGPath');
  const side = Number(svg!.props.vbWidth) * scale;
  const pixels = new Uint8ClampedArray(side * side * 4).fill(255);
  for (const [, x, y] of String(path!.props.d).matchAll(/M(\d+) (\d+)h1v1h-1z/g)) {
    for (let i = 0; i < scale * scale; i++) {
      const row = Number(y) * scale + Math.floor(i / scale);
      const column = Number(x) * scale + (i % scale);
      pixels.fill(0, (row * side + column) * 4, (row * side + column) * 4 + 3);
    }
  }
  return jsQR(pixels, side, side)?.data;
}

test('the personal QR can be read by a scanner, and its code is nowhere on the screen as text', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue('r1');

  await renderRouter('./src/app', { initialUrl: '/' });
  await fireEvent.press(await screen.findByRole('button', { name: 'My QR' }));

  const picture = await screen.findByRole('img', { name: 'Your personal QR code' });
  expect(scan(picture)).toBe('baksis://t/k7Qm2xPa');
  expect(screen.queryByText(/k7Qm2xPa/)).toBeNull();
});

test('the QR screen leads to the Stripe form, and the app checks the result when the user comes back', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue('r1');
  jest.mocked(WebBrowser.openBrowserAsync).mockImplementation(async () => {
    answers['/receiver'] = [200, { status: 'Active' }];
    return { type: WebBrowser.WebBrowserResultType.CANCEL };
  });

  await renderRouter('./src/app', { initialUrl: '/my-qr' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Receive tips' }));
  await fireEvent.press(await screen.findByRole('button', { name: 'Continue with Stripe' }));

  expect(await screen.findByText('You can receive tips.')).toBeOnTheScreen();
  expect(WebBrowser.openBrowserAsync).toHaveBeenCalledWith('https://connect.stripe.test/form');
});

test('scanning ignores other QR codes and opens the first recipient it reads', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue('r1');
  jest.mocked(useCameraPermissions).mockReturnValue([{ granted: true }, jest.fn(), jest.fn()] as never);

  await renderRouter('./src/app', { initialUrl: '/' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Scan QR' }));
  const camera = await screen.findByLabelText('Camera');

  await fireEvent(camera, 'barcodeScanned', { data: 'https://example.com/menu' });
  expect(await screen.findByText('This is not a Bakšiš QR code.')).toBeOnTheScreen();
  expect(screen).toHavePathname('/scan');

  const { onBarcodeScanned } = camera.props;
  await act(() => {
    onBarcodeScanned({ data: 'baksis://t/k7Qm2xPa' });
    // The camera still reports what it sees while the next screen opens.
    onBarcodeScanned({ data: 'baksis://t/AAAAAAAA' });
  });
  expect(await screen.findByText('Marko cannot receive tips yet.')).toBeOnTheScreen();
  expect(screen).toHavePathname('/t/k7Qm2xPa');

  await act(() => router.back());
  expect(screen).toHavePathname('/');
});

test('without permission the scanner explains why it needs the camera', async () => {
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue('r1');
  const ask = jest.fn();
  jest.mocked(useCameraPermissions).mockReturnValue([{ granted: false, canAskAgain: true }, ask, jest.fn()] as never);

  await renderRouter('./src/app', { initialUrl: '/scan' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Allow camera' }));

  expect(ask).toHaveBeenCalled();
  expect(screen.queryByLabelText('Camera')).toBeNull();
});
