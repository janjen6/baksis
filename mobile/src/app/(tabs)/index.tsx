import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Screen } from '@/components/screen';
import { useProfile } from '@/session/use-profile';
import { spacing } from '@/theme';

export default function HomeScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const profile = useProfile();
  return (
    <Screen edges={['left', 'right']}>
      <AppText variant="title" role="heading">
        {profile.data ? t('greetingWithName', { name: profile.data.displayName }) : t('greeting')}
      </AppText>

      <Button title={t('scanQr')} disabled onPress={() => {}} />
      <Button title={t('myQr')} variant="secondary" onPress={() => router.push('/my-qr')} />
      <AppText variant="caption" color="textMuted">
        {t('scanLater')}
      </AppText>

      <View style={styles.section}>
        <AppText variant="heading" role="heading">
          {t('recentTips')}
        </AppText>
        <AppText color="textMuted">{t('noTips')}</AppText>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { marginTop: spacing.md, gap: spacing.xs },
});
