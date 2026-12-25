import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { resetPassword } from '@/api/accounts';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';

export default function ResetPasswordScreen() {
  const { t } = useTranslation();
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
      <AppText>{t('resetCodeSent', { email })}</AppText>
      <Message text={message} tone="error" />
      <TextField
        label={t('code')}
        placeholder="ABCD-EFGH"
        value={code}
        onChangeText={setCode}
        error={fieldErrors.code}
        autoCapitalize="characters"
        autoComplete="one-time-code"
        autoCorrect={false}
      />
      <TextField
        label={t('newPassword')}
        hint={t('newPasswordHint')}
        value={newPassword}
        onChangeText={setNewPassword}
        error={fieldErrors.newPassword}
        autoComplete="new-password"
        secureTextEntry
        onSubmitEditing={submit}
      />
      <Button title={t('changePassword')} onPress={submit} busy={busy} />
    </Screen>
  );
}
