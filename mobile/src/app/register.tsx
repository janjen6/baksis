import { useRouter } from 'expo-router';
import { useState } from 'react';

import { register } from '@/api/accounts';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';

export default function RegisterScreen() {
  const router = useRouter();
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  // The API checks the rules, so they live in one place and the app shows what it answers.
  const { submit, busy, message, fieldErrors } = useSubmit(async () => {
    const profile = await register({ displayName: displayName.trim(), email: email.trim(), password });
    // Replace, because the account exists now and going back to this form makes no sense.
    router.replace({ pathname: '/confirm-email', params: { email: profile.email } });
  });

  return (
    <Screen>
      <Message text={message} tone="error" />
      <TextField
        label="Display name"
        hint="People see this name when they tip you."
        value={displayName}
        onChangeText={setDisplayName}
        error={fieldErrors.displayName}
        autoComplete="name"
      />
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
        hint="At least 10 characters."
        value={password}
        onChangeText={setPassword}
        error={fieldErrors.password}
        autoComplete="new-password"
        secureTextEntry
        onSubmitEditing={submit}
      />
      <Button title="Create account" onPress={submit} busy={busy} />
    </Screen>
  );
}
