import { StyleSheet, View } from 'react-native';

import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Screen } from '@/components/screen';
import { useProfile } from '@/session/use-profile';
import { spacing } from '@/theme';

export default function HomeScreen() {
  const profile = useProfile();
  return (
    <Screen edges={['left', 'right']}>
      <AppText variant="title" role="heading">
        {profile.data ? `Hi, ${profile.data.displayName}` : 'Hi'}
      </AppText>

      <Button title="Scan QR" disabled onPress={() => {}} />
      <Button title="My QR" variant="secondary" disabled onPress={() => {}} />
      <AppText variant="caption" color="textMuted">
        QR codes come with the next versions of the app.
      </AppText>

      <View style={styles.section}>
        <AppText variant="heading" role="heading">
          Recent tips
        </AppText>
        <AppText color="textMuted">No tips yet. The ones you give and receive will show here.</AppText>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { marginTop: spacing.md, gap: spacing.xs },
});
