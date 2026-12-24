import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ActivityIndicator, View } from 'react-native';

import { toUserMessage } from '@/api/api-error';
import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { session } from '@/session';
import { useProfile } from '@/session/use-profile';

export default function ProfileScreen() {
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
          <Detail label="Display name" value={profile.data.displayName} />
          <Detail label="Email" value={profile.data.email} />
          <Button title="Edit name" variant="secondary" onPress={() => router.push('/edit-name')} />
        </>
      ) : profile.isError ? (
        <>
          <Message text={toUserMessage(profile.error)} tone="error" />
          <Button title="Try again" onPress={() => void profile.refetch()} busy={profile.isFetching} />
        </>
      ) : (
        <ActivityIndicator aria-label="Loading your profile" />
      )}
      <Button title="Sign out" variant="secondary" onPress={signOut} busy={isSigningOut} />
      <Button
        title="Delete account"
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
