import { request } from './request';

export type SessionTokens = {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
};

export type UserProfile = {
  id: string;
  email: string;
  displayName: string;
  role: 'User' | 'Admin';
};

export type Registration = { displayName: string; email: string; password: string };

export const register = (registration: Registration) =>
  request<UserProfile>('/auth/register', { method: 'POST', body: registration });

export const confirmEmail = (email: string, code: string) =>
  request<void>('/auth/confirm-email', { method: 'POST', body: { email, code } });

export const resendConfirmation = (email: string) =>
  request<void>('/auth/resend-confirmation', { method: 'POST', body: { email } });

export const forgotPassword = (email: string) =>
  request<void>('/auth/forgot-password', { method: 'POST', body: { email } });

export const resetPassword = (email: string, code: string, newPassword: string) =>
  request<void>('/auth/reset-password', { method: 'POST', body: { email, code, newPassword } });

export const login = (email: string, password: string) =>
  request<SessionTokens>('/auth/login', { method: 'POST', body: { email, password } });

export const refresh = (refreshToken: string) =>
  request<SessionTokens>('/auth/refresh', { method: 'POST', body: { refreshToken } });
