import { i18n } from '@/i18n';

import { ApiError, NetworkError } from './api-error';
import { request } from './request';

const fetchMock = jest.fn();

beforeEach(() => {
  process.env.EXPO_PUBLIC_API_URL = 'http://api.test/';
  fetchMock.mockReset();
  globalThis.fetch = fetchMock;
});

const answer = (status: number, text: string) =>
  fetchMock.mockResolvedValue({ ok: status < 400, status, text: async () => text });

const failure = () => request('/auth/register', { method: 'POST', body: {} }).catch((error: unknown) => error);

test('sends JSON with the access token and returns the JSON answer', async () => {
  answer(200, '{"id":"1"}');

  await expect(request('/x', { method: 'POST', body: { a: 1 }, accessToken: 'abc' })).resolves.toEqual({ id: '1' });

  const [url, init] = fetchMock.mock.calls[0];
  expect(url).toBe('http://api.test/api/v1/x');
  expect(init.body).toBe('{"a":1}');
  expect(init.headers).toMatchObject({ 'Content-Type': 'application/json', Authorization: 'Bearer abc' });
});

test('returns undefined for an answer without a body', async () => {
  answer(204, '');
  await expect(request('/x')).resolves.toBeUndefined();
});

test('gives validation errors the names that the forms use', async () => {
  answer(400, '{"title":"Invalid","errors":{"DisplayName":["Name is required.","Too short."]}}');

  const error = await failure();

  expect(error).toBeInstanceOf(ApiError);
  expect(error).toMatchObject({ status: 400, fieldErrors: { displayName: 'Name is required.' } });
});

test('shows the reason that the API gives', async () => {
  answer(409, '{"detail":"This email is already registered."}');
  expect(await failure()).toMatchObject({ status: 409, message: 'This email is already registered.' });
});

test('survives an error that is not JSON', async () => {
  answer(502, '<html>Bad gateway</html>');
  expect(await failure()).toMatchObject({ status: 502, message: 'Something went wrong. Try again.' });
});

test('reports a missing answer as a network error', async () => {
  fetchMock.mockRejectedValue(new TypeError('Network request failed'));
  expect(await failure()).toBeInstanceOf(NetworkError);
});

test('asks for answers in the language of the app', async () => {
  answer(204, '');
  await i18n.changeLanguage('de');

  await request('/x');

  expect(fetchMock.mock.calls[0][1].headers).toMatchObject({ 'Accept-Language': 'de' });
  await i18n.changeLanguage('en');
});
