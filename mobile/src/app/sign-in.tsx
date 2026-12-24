import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';

import { ApiError } from '@/api/api-error';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';
import { session } from '@/session';

export default function SignInScreen() {
  const router = useRouter();
  const params = useLocalSearchParams<{ email?: string; confirmed?: string }>();
  const [email, setEmail] = useState(params.email ?? '');
  const [password, setPassword] = useState('');

  const { submit, busy, message, fieldErrors } = useSubmit(async () => {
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

  return (
    <Screen>
      {params.confirmed && !message ? <Message text="Your email is confirmed. Sign in to continue." /> : null}
      <Message text={message} tone="error" />
      <TextField
        label="Email"
        value={email}
        onChangeText={setEmail}
        error={fieldErrors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
      />
      <TextField
        label="Password"
        value={password}
        onChangeText={setPassword}
        error={fieldErrors.password}
        autoComplete="current-password"
        secureTextEntry
        onSubmitEditing={submit}
      />
      <Button title="Sign in" onPress={submit} busy={busy} />
    </Screen>
  );
}
