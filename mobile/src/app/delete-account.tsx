import { useState } from 'react';

import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';
import { session } from '@/session';

export default function DeleteAccountScreen() {
  const [password, setPassword] = useState('');
  // There is no navigation here. The session ends, so the root layout opens the welcome screen.
  const { submit, busy, message, fieldErrors } = useSubmit(() => session.deleteAccount(password));

  return (
    <Screen>
      <AppText>This deletes your account, your name and your email for good. It cannot be undone.</AppText>
      <Message text={message} tone="error" />
      <TextField
        label="Password"
        hint="Enter it to confirm that it is you."
        value={password}
        onChangeText={setPassword}
        error={fieldErrors.password}
        autoComplete="current-password"
        secureTextEntry
      />
      <Button title="Delete my account" variant="danger" onPress={submit} busy={busy} />
    </Screen>
  );
}
