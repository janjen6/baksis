import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';

import { confirmEmail, resendConfirmation } from '@/api/accounts';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';

export default function ConfirmEmailScreen() {
  const router = useRouter();
  const { email = '' } = useLocalSearchParams<{ email: string }>();
  const [code, setCode] = useState('');
  const [isCodeSent, setIsCodeSent] = useState(false);

  const confirm = useSubmit(async () => {
    setIsCodeSent(false);
    await confirmEmail(email, code.trim());
    router.dismissTo({ pathname: '/sign-in', params: { email, done: 'confirmed' } });
  });
  const resend = useSubmit(async () => {
    setIsCodeSent(false);
    await resendConfirmation(email);
    setIsCodeSent(true);
  });

  return (
    <Screen>
      <AppText>
        We sent a code to <AppText style={{ fontWeight: 600 }}>{email}</AppText>. It works for 30 minutes.
      </AppText>
      <Message text={confirm.message ?? resend.message} tone="error" />
      <Message text={isCodeSent ? 'A new code is on its way. You can ask for one once a minute.' : undefined} />
      <TextField
        label="Code"
        placeholder="ABCD-EFGH"
        value={code}
        onChangeText={setCode}
        error={confirm.fieldErrors.code}
        autoCapitalize="characters"
        autoComplete="one-time-code"
        autoCorrect={false}
        onSubmitEditing={confirm.submit}
      />
      <Button title="Confirm email" onPress={confirm.submit} busy={confirm.busy} disabled={resend.busy} />
      <Button
        title="Send a new code"
        variant="secondary"
        onPress={resend.submit}
        busy={resend.busy}
        disabled={confirm.busy}
      />
    </Screen>
  );
}
