import { useQuery } from '@tanstack/react-query';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator } from 'react-native';

import { ApiError, toUserMessage } from '@/api/api-error';
import { findRecipient } from '@/api/tip-link';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';

/** Opens after a scan. The address matches the link in the QR, so `baksis://t/...` from outside the app leads here too. */
export default function RecipientScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { code } = useLocalSearchParams<{ code: string }>();
  const recipient = useQuery({ queryKey: ['recipient', code], queryFn: () => findRecipient(code) });

  if (recipient.isError) {
    const isWrongCode = recipient.error instanceof ApiError && recipient.error.status === 404;
    return (
      <Screen>
        <Message text={toUserMessage(recipient.error)} tone="error" />
        {isWrongCode ? (
          <Button title={t('scanAgain')} onPress={() => router.replace('/scan')} />
        ) : (
          <Button title={t('tryAgain')} onPress={() => void recipient.refetch()} busy={recipient.isFetching} />
        )}
      </Screen>
    );
  }

  if (!recipient.data) {
    return (
      <Screen>
        <ActivityIndicator aria-label={t('loadingRecipient')} />
      </Screen>
    );
  }

  const { displayName, canReceiveTips } = recipient.data;
  return (
    <Screen>
      <AppText variant="title" role="heading">
        {displayName}
      </AppText>
      <Message text={canReceiveTips ? t('paymentsLater') : t('recipientNotReady', { name: displayName })} />
      <Button title={t('scanAgain')} variant="secondary" onPress={() => router.replace('/scan')} />
    </Screen>
  );
}
