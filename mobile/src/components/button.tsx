import { ActivityIndicator, Pressable, StyleSheet } from 'react-native';

import { spacing, useColors } from '@/theme';

import { AppText } from './app-text';

type Props = {
  title: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary';
  disabled?: boolean;
  /** Shows a spinner and blocks a second press while the first one is still working. */
  busy?: boolean;
};

export function Button({ title, onPress, variant = 'primary', disabled = false, busy = false }: Props) {
  const colors = useColors();
  const isPrimary = variant === 'primary';
  const isBlocked = disabled || busy;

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
          backgroundColor: isPrimary ? colors.primary : 'transparent',
          borderColor: colors.primary,
          opacity: disabled ? 0.45 : pressed ? 0.75 : 1,
        },
      ]}>
      {busy ? (
        <ActivityIndicator color={isPrimary ? colors.onPrimary : colors.primary} />
      ) : (
        <AppText variant="label" color={isPrimary ? 'onPrimary' : 'primary'} style={styles.title}>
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
