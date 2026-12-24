import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';
import { session } from '@/session';

export default function DeleteAccountScreen() {
  const { t } = useTranslation();
  const [password, setPassword] = useState('');
  // There is no navigation here. The session ends, so the root layout opens the welcome screen.
  const { submit, busy, message, fieldErrors } = useSubmit(() => session.deleteAccount(password));

  return (
    <Screen>
      <AppText>{t('deleteAccountWarning')}</AppText>
      <Message text={message} tone="error" />
      <TextField
        label={t('password')}
        hint={t('deleteAccountPasswordHint')}
        value={password}
        onChangeText={setPassword}
        error={fieldErrors.password}
        autoComplete="current-password"
        secureTextEntry
      />
      <Button title={t('deleteMyAccount')} variant="danger" onPress={submit} busy={busy} />
    </Screen>
  );
}
