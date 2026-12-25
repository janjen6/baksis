import AsyncStorage from '@react-native-async-storage/async-storage';
import * as Localization from 'expo-localization';

import { chooseLanguage, i18n, loadLanguage } from '.';
import { de } from './de';
import { en } from './en';

jest.mock('expo-localization');

const setPhoneLanguages = (...codes: string[]) =>
  jest
    .mocked(Localization.getLocales)
    .mockReturnValue(codes.map((languageCode) => ({ languageCode })) as Localization.Locale[] as never);

beforeEach(async () => {
  await AsyncStorage.clear();
  await i18n.changeLanguage('en');
});

test.each([
  [['de'], 'de'],
  [['sr', 'de', 'en'], 'de'],
  [['sr'], 'en'],
])('a phone set to %j gets the app in %s', async (phone, expected) => {
  setPhoneLanguages(...phone);

  await loadLanguage();

  expect(i18n.language).toBe(expected);
});

test('the chosen language wins over the language of the phone, also after a restart', async () => {
  setPhoneLanguages('de');
  await chooseLanguage('en');
  await i18n.changeLanguage('de');

  await loadLanguage();

  expect(i18n.language).toBe('en');
});

test('every translation has the same {{placeholders}} as the English text', () => {
  const placeholders = (text: string) => text.match(/{{\w+}}/g) ?? [];

  for (const key of Object.keys(en) as (keyof typeof en)[]) {
    expect([key, placeholders(de[key])]).toEqual([key, placeholders(en[key])]);
  }
});
