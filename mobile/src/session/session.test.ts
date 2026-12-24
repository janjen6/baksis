import { ApiError, NetworkError } from '@/api/api-error';

import { Session } from './session';
import type { TokenStorage } from './token-storage';

/** Behaves like the real API: every refresh token works once, and only the newest access token is valid. */
class FakeApi {
  refreshCount = 0;
  isOffline = false;
  private validAccess = '';
  private validRefresh = '';
  private issued = 0;

  readonly fetch = jest.fn(async (url: string, init: RequestInit): Promise<Response> => {
    await Promise.resolve();
    if (this.isOffline) {
      throw new TypeError('Network request failed');
    }

    const path = url.replace(/^.*\/api\/v1/, '');
    const body = init.body ? JSON.parse(init.body as string) : {};
    if (path === '/auth/login') {
      return this.issue();
    }
    if (path === '/auth/refresh') {
      this.refreshCount++;
      return body.refreshToken === this.validRefresh ? this.issue() : respond(401, { detail: 'Sign in again.' });
    }

    const { Authorization } = init.headers as Record<string, string>;
    if (Authorization !== `Bearer ${this.validAccess}`) {
      return respond(401, {});
    }
    if (path === '/auth/logout') {
      this.endSession();
      return respond(204);
    }
    if (path === '/users/me/delete' && body.password !== 'correct horse') {
      return respond(400, { errors: { Password: ['Wrong password.'] } });
    }
    return respond(200, { path });
  });

  expireAccessToken() {
    this.validAccess = 'none';
  }

  endSession() {
    this.validAccess = 'none';
    this.validRefresh = 'none';
  }

  private issue() {
    this.issued++;
    this.validAccess = `access-${this.issued}`;
    this.validRefresh = `refresh-${this.issued}`;
    return respond(200, { accessToken: this.validAccess, accessTokenExpiresAt: '', refreshToken: this.validRefresh });
  }
}

const respond = (status: number, body?: unknown) =>
  ({
    ok: status < 400,
    status,
    text: async () => (body === undefined ? '' : JSON.stringify(body)),
  }) as Response;

function createStorage(saved: string | null = null): TokenStorage & { saved: string | null } {
  const storage: ReturnType<typeof createStorage> = {
    saved,
    read: async () => storage.saved,
    write: async (token: string) => {
      storage.saved = token;
    },
    clear: async () => {
      storage.saved = null;
    },
  };
  return storage;
}

let api: FakeApi;

beforeEach(() => {
  process.env.EXPO_PUBLIC_API_URL = 'http://api.test';
  api = new FakeApi();
  globalThis.fetch = api.fetch as unknown as typeof fetch;
});

async function signIn(storage = createStorage()) {
  const session = new Session(storage);
  await session.restore();
  await session.signIn('ana@example.com', 'correct horse');
  return { session, storage };
}

test('starts signed out when no token is saved', async () => {
  const session = new Session(createStorage());
  expect(session.getStatus()).toBe('loading');

  await session.restore();

  expect(session.getStatus()).toBe('signedOut');
});

test('stays signed in after a restart, and opens offline', async () => {
  const { storage } = await signIn();
  api.isOffline = true;

  const restarted = new Session(storage);
  await restarted.restore();

  expect(restarted.getStatus()).toBe('signedIn');
});

test('starts signed out when the saved token cannot be read', async () => {
  const storage = { ...createStorage(), read: () => Promise.reject(new Error('Could not decrypt')) };
  const session = new Session(storage);

  await session.restore();

  expect(session.getStatus()).toBe('signedOut');
});

test('gets a new access token when the old one has expired, and saves the new refresh token', async () => {
  const { session, storage } = await signIn();
  api.expireAccessToken();

  await expect(session.request('/users/me')).resolves.toEqual({ path: '/users/me' });

  expect(api.refreshCount).toBe(1);
  expect(storage.saved).toBe('refresh-2');
});

test('refreshes once when several requests need it at the same time', async () => {
  const { session } = await signIn();
  api.expireAccessToken();

  await Promise.all([session.request('/a'), session.request('/b'), session.request('/c')]);

  expect(api.refreshCount).toBe(1);
  expect(session.getStatus()).toBe('signedIn');
});

test('signs out when the server has ended the session', async () => {
  const { session, storage } = await signIn();
  api.endSession();

  await expect(session.request('/users/me')).rejects.toBeInstanceOf(ApiError);

  expect(session.getStatus()).toBe('signedOut');
  expect(storage.saved).toBeNull();
});

test('stays signed in when a refresh fails because there is no network', async () => {
  const { storage } = await signIn();
  // After a restart there is no access token, so the first request starts with a refresh.
  const session = new Session(storage);
  await session.restore();
  api.isOffline = true;

  await expect(session.request('/users/me')).rejects.toBeInstanceOf(NetworkError);

  expect(session.getStatus()).toBe('signedIn');
  expect(storage.saved).toBe('refresh-1');
});

test('ends the session on the server when the user signs out', async () => {
  const { session, storage } = await signIn();
  const stolen = createStorage(storage.saved);

  await session.signOut();

  expect(session.getStatus()).toBe('signedOut');
  const thief = new Session(stolen);
  await thief.restore();
  await expect(thief.request('/users/me')).rejects.toBeInstanceOf(ApiError);
});

test('signs out on the phone even when the server cannot be reached', async () => {
  const { session, storage } = await signIn();
  api.isOffline = true;

  await session.signOut();

  expect(session.getStatus()).toBe('signedOut');
  expect(storage.saved).toBeNull();
});

test('signing out during a refresh ends the session for good', async () => {
  const { session, storage } = await signIn();
  api.expireAccessToken();

  const slow = session.request('/users/me').catch(() => {});
  await Promise.all([slow, session.signOut()]);

  expect(api.refreshCount).toBe(1);
  expect(session.getStatus()).toBe('signedOut');
  expect(storage.saved).toBeNull();
});

test('deleting the account signs out only when the server accepts the password', async () => {
  const { session, storage } = await signIn();

  await expect(session.deleteAccount('wrong')).rejects.toMatchObject({ fieldErrors: { password: 'Wrong password.' } });
  expect(session.getStatus()).toBe('signedIn');

  await session.deleteAccount('correct horse');
  expect(session.getStatus()).toBe('signedOut');
  expect(storage.saved).toBeNull();
});
