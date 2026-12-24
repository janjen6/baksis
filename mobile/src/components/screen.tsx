import type { PropsWithChildren } from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { type Edge, SafeAreaView } from 'react-native-safe-area-context';

import { spacing, useColors } from '@/theme';

type Props = PropsWithChildren<{
  /** The sides where the screen must keep clear of the notch and the home bar. */
  edges?: Edge[];
}>;

export function Screen({ children, edges = ['bottom', 'left', 'right'] }: Props) {
  const colors = useColors();
  return (
    <SafeAreaView edges={edges} style={[styles.screen, { backgroundColor: colors.background }]}>
      <ScrollView
        automaticallyAdjustKeyboardInsets
        // Without this, the first tap on a button only closes the keyboard.
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={styles.content}>
        {children}
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1 },
  content: {
    flexGrow: 1,
    width: '100%',
    maxWidth: 480,
    alignSelf: 'center',
    padding: spacing.lg,
    gap: spacing.md,
  },
});
