import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { ApiError } from '@/api/api-error';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';
import { session } from '@/session';

const doneTexts = { confirmed: 'emailConfirmed', reset: 'passwordChanged' } as const;

export default function SignInScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const params = useLocalSearchParams<{ email?: string; done?: keyof typeof doneTexts }>();
  const [email, setEmail] = useState(params.email ?? '');
  const [password, setPassword] = useState('');

  const { submit, clearError, busy, message, fieldErrors } = useSubmit(async () => {
    try {
      // There is no navigation here. The root layout sees the new status and opens the home screen.
      await session.signIn(email.trim(), password);
    } catch (error) {
      if (!(error instanceof ApiError && error.status === 403)) {
        throw error;
      }
      // The password is right, but the email is not confirmed yet.
      router.push({ pathname: '/confirm-email', params: { email: email.trim() } });
    }
  });

  const openForgotPassword = () => {
    // This screen stays open underneath, and the user comes back to it with a new password.
    clearError();
    setPassword('');
    router.push({ pathname: '/forgot-password', params: { email: email.trim() } });
  };

  return (
    <Screen>
      <Message text={params.done && !message ? t(doneTexts[params.done]) : undefined} />
      <Message text={message} tone="error" />
      <TextField
        label={t('email')}
        value={email}
        onChangeText={setEmail}
        error={fieldErrors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
      />
      <TextField
        label={t('password')}
        value={password}
        onChangeText={setPassword}
        error={fieldErrors.password}
        autoComplete="current-password"
        secureTextEntry
        onSubmitEditing={submit}
      />
      <Button title={t('signIn')} onPress={submit} busy={busy} />
      <Button
        title={t('forgotPasswordLink')}
        variant="text"
        disabled={busy}
        onPress={openForgotPassword}
      />
    </Screen>
  );
}
