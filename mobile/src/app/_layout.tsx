import { QueryClientProvider } from '@tanstack/react-query';
import { DarkTheme, DefaultTheme, SplashScreen, Stack, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useEffect } from 'react';
import { useColorScheme } from 'react-native';

import { queryClient } from '@/api/query-client';
import { session, useSessionStatus } from '@/session';
import { useColors } from '@/theme';

// Keep the splash screen until we know if the user is signed in. Otherwise the wrong screen flashes.
SplashScreen.preventAutoHideAsync();

export default function RootLayout() {
  const status = useSessionStatus();
  const colors = useColors();
  const base = useColorScheme() === 'dark' ? DarkTheme : DefaultTheme;

  useEffect(() => {
    void session.restore();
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
            <Stack.Screen name="edit-name" options={{ title: 'Edit name' }} />
            <Stack.Screen name="delete-account" options={{ title: 'Delete account' }} />
          </Stack.Protected>
          <Stack.Protected guard={status === 'signedOut'} redirectTo="(tabs)">
            <Stack.Screen name="welcome" options={{ headerShown: false }} />
            <Stack.Screen name="register" options={{ title: 'Create account' }} />
            <Stack.Screen name="confirm-email" options={{ title: 'Confirm email' }} />
            <Stack.Screen name="sign-in" options={{ title: 'Sign in' }} />
            <Stack.Screen name="forgot-password" options={{ title: 'Forgot password' }} />
            <Stack.Screen name="reset-password" options={{ title: 'New password' }} />
          </Stack.Protected>
        </Stack>
        <StatusBar style="auto" />
      </ThemeProvider>
    </QueryClientProvider>
  );
}
