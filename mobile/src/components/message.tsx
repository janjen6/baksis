import { StyleSheet, View } from 'react-native';

import { spacing, useColors } from '@/theme';

import { AppText } from './app-text';

type Props = {
  text: string | undefined;
  tone?: 'info' | 'error';
};

/** A short message above a form. It renders nothing while there is no text. */
export function Message({ text, tone = 'info' }: Props) {
  const colors = useColors();
  if (!text) {
    return null;
  }

  const color = tone === 'error' ? 'danger' : 'text';
  return (
    <View
      role={tone === 'error' ? 'alert' : 'status'}
      style={[styles.box, { backgroundColor: colors.surface, borderColor: colors[color] }]}>
      <AppText variant="caption" color={color}>
        {text}
      </AppText>
    </View>
  );
}

const styles = StyleSheet.create({
  box: { borderRadius: 12, borderWidth: 1, padding: spacing.md },
});
