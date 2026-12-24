import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';

import { resetPassword } from '@/api/accounts';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';

export default function ResetPasswordScreen() {
  const router = useRouter();
  const { email = '' } = useLocalSearchParams<{ email: string }>();
  const [code, setCode] = useState('');
  const [newPassword, setNewPassword] = useState('');

  const { submit, busy, message, fieldErrors } = useSubmit(async () => {
    await resetPassword(email, code.trim(), newPassword);
    router.dismissTo({ pathname: '/sign-in', params: { email, done: 'reset' } });
  });

  return (
    <Screen>
      {/* "If", because the API does not say whether the email has an account. */}
      <AppText>
        If <AppText style={{ fontWeight: 600 }}>{email}</AppText> has an account, a code is on its way. It works for 30
        minutes.
      </AppText>
      <Message text={message} tone="error" />
      <TextField
        label="Code"
        placeholder="ABCD-EFGH"
        value={code}
        onChangeText={setCode}
        error={fieldErrors.code}
        autoCapitalize="characters"
        autoComplete="one-time-code"
        autoCorrect={false}
      />
      <TextField
        label="New password"
        hint="At least 10 characters. You will be signed out on all devices."
        value={newPassword}
        onChangeText={setNewPassword}
        error={fieldErrors.newPassword}
        autoComplete="new-password"
        secureTextEntry
        onSubmitEditing={submit}
      />
      <Button title="Change password" onPress={submit} busy={busy} />
    </Screen>
  );
}
