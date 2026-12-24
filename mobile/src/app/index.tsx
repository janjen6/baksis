import { AppText } from '@/components/app-text';
import { Screen } from '@/components/screen';

export default function StartScreen() {
  return (
    <Screen edges={['top', 'bottom', 'left', 'right']}>
      <AppText variant="title" role="heading">
        Bakšiš
      </AppText>
      <AppText color="textMuted">Tips by QR code, without cash.</AppText>
    </Screen>
  );
}
