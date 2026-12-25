import { useTranslation } from 'react-i18next';
import { ActivityIndicator } from 'react-native';

import { toUserMessage } from '@/api/api-error';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { QrCode } from '@/components/qr-code';
import { Screen } from '@/components/screen';
import { usePersonalQr } from '@/session/use-personal-qr';

export default function MyQrScreen() {
  const { t } = useTranslation();
  const qr = usePersonalQr();

  return (
    <Screen>
      {qr.data ? (
        <>
          <QrCode value={qr.data.link} label={t('myQrPicture')} />
          <AppText color="textMuted">{t('myQrHint')}</AppText>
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
