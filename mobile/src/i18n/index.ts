import AsyncStorage from '@react-native-async-storage/async-storage';
import { getLocales } from 'expo-localization';
import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';

import { de } from './de';
import { en } from './en';

export const languages = { en: 'English', de: 'Deutsch' };

export type Language = keyof typeof languages;

const STORAGE_KEY = 'language';

const isLanguage = (value: string | null | undefined): value is Language => value === 'en' || value === 'de';

void i18n.use(initReactI18next).init({
  lng: 'en',
  fallbackLng: 'en',
  resources: { en: { translation: en }, de: { translation: de } },
  // React Native shows text as it is, so HTML escaping would only damage names such as "Ana & Eva".
  interpolation: { escapeValue: false },
});

/** Uses the language that the user chose. Without a choice, follows the phone. */
export async function loadLanguage(): Promise<void> {
  // A setting that cannot be read is no reason to stop the app.
  const chosen = await AsyncStorage.getItem(STORAGE_KEY).catch(() => null);
  const supported = getLocales().map((locale) => locale.languageCode).find(isLanguage);
  await i18n.changeLanguage(isLanguage(chosen) ? chosen : supported);
}

export async function chooseLanguage(language: Language): Promise<void> {
  await i18n.changeLanguage(language);
  await AsyncStorage.setItem(STORAGE_KEY, language);
}

export { i18n };
