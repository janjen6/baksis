import { useColorScheme } from 'react-native';

const light = {
  background: '#FFFFFF',
  surface: '#F1F5F4',
  text: '#10201E',
  textMuted: '#526461',
  border: '#80918E',
  primary: '#0F766E',
  onPrimary: '#FFFFFF',
  danger: '#B42318',
  onDanger: '#FFFFFF',
};

const dark: typeof light = {
  background: '#0B1413',
  surface: '#172321',
  text: '#EDF4F2',
  textMuted: '#A3B5B1',
  border: '#6C7F7B',
  primary: '#2DD4BF',
  onPrimary: '#04211D',
  danger: '#FDA29B',
  onDanger: '#3B0A06',
};

export type Color = keyof typeof light;

export const spacing = { xs: 4, sm: 8, md: 16, lg: 24, xl: 40 } as const;

/** The colors for the phone's current mode, light or dark. */
export function useColors() {
  return useColorScheme() === 'dark' ? dark : light;
}
