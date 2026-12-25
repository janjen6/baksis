import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { forgotPassword } from '@/api/accounts';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';

export default function ForgotPasswordScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const params = useLocalSearchParams<{ email?: string }>();
  const [email, setEmail] = useState(params.email ?? '');

  const { submit, busy, message, fieldErrors } = useSubmit(async () => {
    await forgotPassword(email.trim());
    router.push({ pathname: '/reset-password', params: { email: email.trim() } });
  });

  return (
    <Screen>
      <AppText>{t('forgotPasswordIntro')}</AppText>
      <Message text={message} tone="error" />
      <TextField
        label={t('email')}
        value={email}
        onChangeText={setEmail}
        error={fieldErrors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        onSubmitEditing={submit}
      />
      <Button title={t('sendCode')} onPress={submit} busy={busy} />
    </Screen>
  );
}
