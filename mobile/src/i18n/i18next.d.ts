import type { Texts } from './en';

// With this, a wrong key in t('...') is a compile error.
declare module 'i18next' {
  interface CustomTypeOptions {
    resources: { translation: Texts };
  }
}
