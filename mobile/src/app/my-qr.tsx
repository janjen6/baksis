import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator } from 'react-native';

import { toUserMessage } from '@/api/api-error';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { QrCode } from '@/components/qr-code';
import { Screen } from '@/components/screen';
import { usePersonalQr } from '@/session/use-personal-qr';
import { useReceiver } from '@/session/use-receiver';

export default function MyQrScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const qr = usePersonalQr();
  const receiver = useReceiver();
  // If the check fails, show only the QR. A warning that may be wrong is worse than none.
  const cannotReceive = receiver.data !== undefined && receiver.data.status !== 'Active';

  return (
    <Screen>
      {qr.data ? (
        <>
          <QrCode value={qr.data.link} label={t('myQrPicture')} />
          <AppText color="textMuted">{t('myQrHint')}</AppText>
          {cannotReceive && (
            <>
              <Message text={t('qrNotActive')} />
              <Button title={t('receiveTips')} onPress={() => router.push('/receive-tips')} />
            </>
          )}
        </>
      ) : qr.isError ? (
        <>
          <Message text={toUserMessage(qr.error)} tone="error" />
          <Button title={t('tryAgain')} onPress={() => void qr.refetch()} busy={qr.isFetching} />
        </>
      ) : (
        <ActivityIndicator aria-label={t('loadingQr')} />
      )}
    </Screen>
  );
}
