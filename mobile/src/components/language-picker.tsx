import { useTranslation } from 'react-i18next';
import { Pressable, StyleSheet, View } from 'react-native';

import { chooseLanguage, type Language, languages } from '@/i18n';
import { spacing, useColors } from '@/theme';

import { AppText } from './app-text';

export function LanguagePicker() {
  const colors = useColors();
  const { t, i18n } = useTranslation();

  return (
    <View style={styles.picker}>
      <AppText variant="caption" color="textMuted">
        {t('language')}
      </AppText>
      <View role="radiogroup" aria-label={t('language')} style={styles.options}>
        {(Object.keys(languages) as Language[]).map((language) => {
          const isSelected = i18n.language === language;
          return (
            <Pressable
              key={language}
              role="radio"
              aria-checked={isSelected}
              onPress={() => void chooseLanguage(language)}
              style={[
                styles.option,
                {
                  borderColor: isSelected ? colors.primary : colors.border,
                  backgroundColor: isSelected ? colors.surface : 'transparent',
                },
              ]}>
              {/* Each language has its own name, so people find theirs even when they cannot read the rest. */}
              <AppText variant="label" color={isSelected ? 'primary' : 'text'}>
                {languages[language]}
              </AppText>
            </Pressable>
          );
        })}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  picker: { gap: spacing.xs },
  options: { flexDirection: 'row', gap: spacing.sm },
  option: {
    flex: 1,
    minHeight: 48,
    borderRadius: 12,
    borderWidth: 1,
    alignItems: 'center',
    justifyContent: 'center',
  },
});
