import { useRouter } from 'expo-router';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ActivityIndicator, View } from 'react-native';

import { toUserMessage } from '@/api/api-error';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { LanguagePicker } from '@/components/language-picker';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { session } from '@/session';
import { useProfile } from '@/session/use-profile';

export default function ProfileScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const profile = useProfile();
  const [isSigningOut, setIsSigningOut] = useState(false);

  const signOut = () => {
    setIsSigningOut(true);
    void session.signOut();
  };

  return (
    <Screen edges={['left', 'right']}>
      {profile.data ? (
        <>
          <Detail label={t('displayName')} value={profile.data.displayName} />
          <Detail label={t('email')} value={profile.data.email} />
          <Button title={t('editName')} variant="secondary" onPress={() => router.push('/edit-name')} />
        </>
      ) : profile.isError ? (
        <>
          <Message text={toUserMessage(profile.error)} tone="error" />
          <Button title={t('tryAgain')} onPress={() => void profile.refetch()} busy={profile.isFetching} />
        </>
      ) : (
        <ActivityIndicator aria-label={t('loadingProfile')} />
      )}
      <Button title={t('receiveTips')} variant="secondary" onPress={() => router.push('/receive-tips')} />
      <LanguagePicker />
      <Button title={t('signOut')} variant="secondary" onPress={signOut} busy={isSigningOut} />
      <Button
        title={t('deleteAccount')}
        variant="text"
        disabled={isSigningOut}
        onPress={() => router.push('/delete-account')}
      />
    </Screen>
  );
}

function Detail({ label, value }: { label: string; value: string }) {
  return (
    <View>
      <AppText variant="caption" color="textMuted">
        {label}
      </AppText>
      <AppText>{value}</AppText>
    </View>
  );
}
