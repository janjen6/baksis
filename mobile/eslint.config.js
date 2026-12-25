const { defineConfig } = require('eslint/config');
const expoConfig = require('eslint-config-expo/flat');

module.exports = defineConfig([
  expoConfig,
  // i18next is made to be used as `i18n.t`, although it also exports `t` on its own.
  { rules: { 'import/no-named-as-default-member': 'off' } },
  { ignores: ['dist/*'] },
]);
