import { StyleSheet, Text, type TextProps } from 'react-native';

import { type Color, useColors } from '@/theme';

type Props = TextProps & {
  variant?: keyof typeof styles;
  color?: Color;
};

export function AppText({ variant = 'body', color = 'text', style, ...rest }: Props) {
  const colors = useColors();
  return <Text style={[styles[variant], { color: colors[color] }, style]} {...rest} />;
}

const styles = StyleSheet.create({
  title: { fontSize: 28, lineHeight: 34, fontWeight: 700 },
  heading: { fontSize: 18, lineHeight: 24, fontWeight: 600 },
  body: { fontSize: 16, lineHeight: 24 },
  label: { fontSize: 14, lineHeight: 20, fontWeight: 600 },
  caption: { fontSize: 14, lineHeight: 20 },
});
