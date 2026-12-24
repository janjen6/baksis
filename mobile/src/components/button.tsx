import { ActivityIndicator, Pressable, StyleSheet } from 'react-native';

import { type Color, spacing, useColors } from '@/theme';

import { AppText } from './app-text';

type Look = { background?: Color; border?: Color; content: Color };

const looks = {
  primary: { background: 'primary', border: 'primary', content: 'onPrimary' },
  secondary: { border: 'primary', content: 'primary' },
  danger: { background: 'danger', border: 'danger', content: 'onDanger' },
  text: { content: 'primary' },
} satisfies Record<string, Look>;

type Props = {
  title: string;
  onPress: () => void;
  variant?: keyof typeof looks;
  disabled?: boolean;
  /** Shows a spinner and blocks a second press while the first one is still working. */
  busy?: boolean;
};

export function Button({ title, onPress, variant = 'primary', disabled = false, busy = false }: Props) {
  const colors = useColors();
  const isBlocked = disabled || busy;
  const { background, border, content }: Look = looks[variant];

  return (
    <Pressable
      role="button"
      aria-label={title}
      aria-busy={busy}
      disabled={isBlocked}
      onPress={onPress}
      style={({ pressed }) => [
        styles.button,
        {
          backgroundColor: background ? colors[background] : 'transparent',
          borderColor: border ? colors[border] : 'transparent',
          opacity: disabled ? 0.45 : pressed ? 0.75 : 1,
        },
      ]}>
      {busy ? (
        <ActivityIndicator color={colors[content]} />
      ) : (
        <AppText variant="label" color={content} style={styles.title}>
          {title}
        </AppText>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    minHeight: 52,
    borderRadius: 12,
    borderWidth: 1,
    paddingHorizontal: spacing.md,
    paddingVertical: spacing.sm,
    alignItems: 'center',
    justifyContent: 'center',
  },
  title: { fontSize: 16 },
});
