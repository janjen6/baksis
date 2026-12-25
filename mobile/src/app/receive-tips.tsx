import * as WebBrowser from 'expo-web-browser';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator } from 'react-native';

import { toUserMessage } from '@/api/api-error';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { useSubmit } from '@/components/use-submit';
import { createOnboardingLink, useReceiver } from '@/session/use-receiver';

export default function ReceiveTipsScreen() {
  const { t } = useTranslation();
  const receiver = useReceiver();
  const onboarding = useSubmit(async () => {
    // Stripe allows its form only in a real browser, not in a web view inside the app.
    await WebBrowser.openBrowserAsync(await createOnboardingLink());
    await receiver.refetch();
  });

  if (!receiver.data) {
    return (
      <Screen>
        {receiver.isError ? (
          <>
            <Message text={toUserMessage(receiver.error)} tone="error" />
            <Button title={t('tryAgain')} onPress={() => void receiver.refetch()} busy={receiver.isFetching} />
          </>
        ) : (
          <ActivityIndicator aria-label={t('loadingReceiver')} />
        )}
      </Screen>
    );
  }

  const { status } = receiver.data;
  if (status === 'Active') {
    return (
      <Screen>
        <Message text={t('receivingActive')} />
      </Screen>
    );
  }

  return (
    <Screen>
      <Message text={onboarding.message} tone="error" />
      {status === 'Pending' ? (
        <>
          <Message text={t('receivingPending')} />
          <Button title={t('continueWithStripe')} onPress={onboarding.submit} busy={onboarding.busy} />
          <Button
            title={t('checkAgain')}
            variant="secondary"
            onPress={() => void receiver.refetch()}
            busy={receiver.isFetching}
          />
        </>
      ) : (
        <>
          <AppText>{t('receivingIntro')}</AppText>
          <AppText color="textMuted">{t('receivingPrivacy')}</AppText>
          <Button title={t('continueWithStripe')} onPress={onboarding.submit} busy={onboarding.busy} />
        </>
      )}
    </Screen>
  );
}
