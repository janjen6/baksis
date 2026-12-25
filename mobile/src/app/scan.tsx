import { CameraView, useCameraPermissions } from 'expo-camera';
import { useIsFocused, useRouter } from 'expo-router';
import { useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator, Linking, StyleSheet, View } from 'react-native';

import { parseTipLink } from '@/api/tip-link';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';

export default function ScanScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const isFocused = useIsFocused();
  const [permission, requestPermission] = useCameraPermissions();
  const [isOtherQr, setIsOtherQr] = useState(false);
  const isDone = useRef(false);

  const handleScan = ({ data }: { data: string }) => {
    // The camera reports the same QR many times a second, so only the first report opens the next screen.
    if (isDone.current) {
      return;
    }

    const code = parseTipLink(data);
    if (!code) {
      setIsOtherQr(true);
      return;
    }

    isDone.current = true;
    // Replace, so that going back leads to the home screen instead of to the camera.
    router.replace({ pathname: '/t/[code]', params: { code } });
  };

  if (!permission) {
    return (
      <Screen>
        <ActivityIndicator aria-label={t('loadingCamera')} />
      </Screen>
    );
  }

  if (!permission.granted) {
    return (
      <Screen>
        <AppText>{t('cameraReason')}</AppText>
        {permission.canAskAgain ? (
          <Button title={t('allowCamera')} onPress={() => void requestPermission()} />
        ) : (
          // After a refusal the phone does not show its question again. Only the settings can change it.
          <Button title={t('openSettings')} onPress={() => void Linking.openSettings()} />
        )}
      </Screen>
    );
  }

  return (
    <Screen>
      <AppText>{t('scanHint')}</AppText>
      {/* Turn the camera off as soon as another screen covers this one. */}
      {isFocused && (
        <View style={styles.camera}>
          <CameraView
            aria-label={t('camera')}
            style={StyleSheet.absoluteFill}
            barcodeScannerSettings={qrOnly}
            onBarcodeScanned={handleScan}
          />
        </View>
      )}
      {isOtherQr && <Message text={t('otherQr')} tone="error" />}
    </Screen>
  );
}

const qrOnly = { barcodeTypes: ['qr' as const] };

const styles = StyleSheet.create({
  camera: { width: '100%', aspectRatio: 3 / 4, borderRadius: 12, overflow: 'hidden' },
});
