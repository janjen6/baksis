import { QueryClientProvider } from '@tanstack/react-query';
import { DarkTheme, DefaultTheme, SplashScreen, Stack, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useColorScheme } from 'react-native';

import { queryClient } from '@/api/query-client';
import { loadLanguage } from '@/i18n';
import { session, useSessionStatus } from '@/session';
import { useColors } from '@/theme';

// Keep the splash screen until we know if the user is signed in. Otherwise the wrong screen flashes.
SplashScreen.preventAutoHideAsync();

export default function RootLayout() {
  const { t } = useTranslation();
  const status = useSessionStatus();
  const colors = useColors();
  const base = useColorScheme() === 'dark' ? DarkTheme : DefaultTheme;

  useEffect(() => {
    // The language comes first, so the first screen is already in the right one.
    void loadLanguage().finally(() => session.restore());
  }, []);

  useEffect(() => {
    if (status !== 'loading') {
      SplashScreen.hide();
    }
    if (status === 'signedOut') {
      // The next user of this phone must not see the data of the previous one.
      queryClient.clear();
    }
  }, [status]);

  if (status === 'loading') {
    return null;
  }

  const theme = {
    ...base,
    colors: { ...base.colors, primary: colors.primary, background: colors.background, card: colors.background },
  };

  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider value={theme}>
        <Stack screenOptions={{ headerShadowVisible: false, headerBackButtonDisplayMode: 'minimal' }}>
          <Stack.Protected guard={status === 'signedIn'} redirectTo="welcome">
            <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
            <Stack.Screen name="scan" options={{ title: t('scanQr') }} />
            <Stack.Screen name="t/[code]" options={{ title: t('giveTip') }} />
            <Stack.Screen name="my-qr" options={{ title: t('myQr') }} />
            <Stack.Screen name="receive-tips" options={{ title: t('receiveTips') }} />
            <Stack.Screen name="edit-name" options={{ title: t('editName') }} />
            <Stack.Screen name="delete-account" options={{ title: t('deleteAccount') }} />
          </Stack.Protected>
          <Stack.Protected guard={status === 'signedOut'} redirectTo="(tabs)">
            <Stack.Screen name="welcome" options={{ headerShown: false }} />
            <Stack.Screen name="register" options={{ title: t('createAccount') }} />
            <Stack.Screen name="confirm-email" options={{ title: t('confirmEmail') }} />
            <Stack.Screen name="sign-in" options={{ title: t('signIn') }} />
            <Stack.Screen name="forgot-password" options={{ title: t('forgotPassword') }} />
            <Stack.Screen name="reset-password" options={{ title: t('newPassword') }} />
          </Stack.Protected>
        </Stack>
        <StatusBar style="auto" />
      </ThemeProvider>
    </QueryClientProvider>
  );
}
