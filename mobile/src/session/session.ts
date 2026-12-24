import * as accounts from '@/api/accounts';
import { ApiError } from '@/api/api-error';
import { request, type RequestOptions } from '@/api/request';

import type { TokenStorage } from './token-storage';

export type SessionStatus = 'loading' | 'signedOut' | 'signedIn';

/**
 * The signed-in user's tokens. The access token lives only in memory, because it lasts 15 minutes.
 * The refresh token is also in secure storage, so the user stays signed in after the app closes.
 */
export class Session {
  private status: SessionStatus = 'loading';
  private accessToken: string | null = null;
  private refreshToken: string | null = null;
  private pendingRefresh: Promise<string> | null = null;
  private readonly listeners = new Set<() => void>();

  constructor(private readonly storage: TokenStorage) {}

  getStatus = () => this.status;

  subscribe = (listener: () => void) => {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  };

  /** Reads the saved token when the app starts. It needs no network, so the app also opens offline. */
  async restore(): Promise<void> {
    try {
      this.refreshToken = await this.storage.read();
    } catch {
      // The phone could not decrypt the token, for example after a restored backup. Sign in again.
      this.refreshToken = null;
    }
    this.setStatus(this.refreshToken ? 'signedIn' : 'signedOut');
  }

  async signIn(email: string, password: string): Promise<void> {
    await this.save(await accounts.login(email, password));
    this.setStatus('signedIn');
  }

  async signOut(): Promise<void> {
    try {
      await this.request('/auth/logout', { method: 'POST', body: { refreshToken: this.refreshToken } });
    } catch {
      // Without a network the server keeps the session until it expires, but this phone forgets it now.
    }
    await this.forget();
  }

  /** Deletes the account on the server. The phone forgets the session only when that worked. */
  async deleteAccount(password: string): Promise<void> {
    await this.request('/users/me/delete', { method: 'POST', body: { password } });
    await this.forget();
  }

  /** Sends a request as the signed-in user. When the access token has expired, gets a new one and tries again. */
  async request<T>(path: string, options: Omit<RequestOptions, 'accessToken'> = {}): Promise<T> {
    const accessToken = this.accessToken ?? (await this.refresh());
    try {
      return await request<T>(path, { ...options, accessToken });
    } catch (error) {
      if (!isUnauthorized(error)) {
        throw error;
      }
    }

    // Another request may have refreshed in the meantime. Then its token is already here.
    const isAlreadyRefreshed = this.accessToken !== null && this.accessToken !== accessToken;
    const newAccessToken = isAlreadyRefreshed ? this.accessToken! : await this.refresh();
    return request<T>(path, { ...options, accessToken: newAccessToken });
  }

  /**
   * The API accepts each refresh token once and ends the session when it sees one again. So when several
   * requests need a new access token at the same moment, they all wait for the same refresh.
   */
  private refresh(): Promise<string> {
    this.pendingRefresh ??= this.exchangeRefreshToken().finally(() => {
      this.pendingRefresh = null;
    });
    return this.pendingRefresh;
  }

  private async exchangeRefreshToken(): Promise<string> {
    if (!this.refreshToken) {
      throw new ApiError(401, 'Sign in again.');
    }

    let tokens: accounts.SessionTokens;
    try {
      tokens = await accounts.refresh(this.refreshToken);
    } catch (error) {
      // Only a 401 means that the session is over. After a network error the token may still be good.
      if (isUnauthorized(error)) {
        await this.forget();
      }
      throw error;
    }

    await this.save(tokens);
    return tokens.accessToken;
  }

  private async save(tokens: accounts.SessionTokens): Promise<void> {
    this.accessToken = tokens.accessToken;
    this.refreshToken = tokens.refreshToken;
    await this.storage.write(tokens.refreshToken);
  }

  private async forget(): Promise<void> {
    this.accessToken = null;
    this.refreshToken = null;
    this.setStatus('signedOut');
    await this.storage.clear();
  }

  private setStatus(status: SessionStatus): void {
    this.status = status;
    this.listeners.forEach((listener) => listener());
  }
}

const isUnauthorized = (error: unknown) => error instanceof ApiError && error.status === 401;
