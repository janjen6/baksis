import { useRouter } from 'expo-router';
import { Image, StyleSheet, View } from 'react-native';

import { AppText } from '@/components/app-text';
import { Button } from '@/components/button';
import { Screen } from '@/components/screen';
import { spacing } from '@/theme';

export default function WelcomeScreen() {
  const router = useRouter();
  return (
    <Screen edges={['top', 'bottom', 'left', 'right']}>
      <View style={styles.intro}>
        <Image source={require('../../assets/icon.png')} style={styles.logo} accessible={false} />
        <AppText variant="title" role="heading">
          Bakšiš
        </AppText>
        <AppText color="textMuted" style={styles.centered}>
          Tips by QR code, without cash.
        </AppText>
      </View>
      <Button title="Create account" onPress={() => router.push('/register')} />
      <Button title="Sign in" variant="secondary" onPress={() => router.push('/sign-in')} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  intro: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: spacing.md },
  logo: { width: 112, height: 112, borderRadius: 26 },
  centered: { textAlign: 'center' },
});
