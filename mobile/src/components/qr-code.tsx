import { create } from 'qrcode';
import { StyleSheet, View } from 'react-native';
import Svg, { Path, Rect } from 'react-native-svg';

// Scanners need an empty border as wide as 4 modules (the small squares) to find the code.
const border = 4;

type Props = {
  value: string;
  /** What a screen reader says instead of the picture. */
  label: string;
};

/** Draws a QR code. It is black on white in dark mode too, because many scanners cannot read inverted colors. */
export function QrCode({ value, label }: Props) {
  const { modules } = create(value, { errorCorrectionLevel: 'M' });
  const side = modules.size + 2 * border;

  // One path for all the dark modules. A separate element for each of them would be hundreds of views.
  let path = '';
  for (let row = 0; row < modules.size; row++) {
    for (let column = 0; column < modules.size; column++) {
      if (modules.get(row, column)) {
        path += `M${column + border} ${row + border}h1v1h-1z`;
      }
    }
  }

  return (
    <View accessible role="img" aria-label={label} style={styles.code}>
      <Svg width="100%" height="100%" viewBox={`0 0 ${side} ${side}`}>
        <Rect width={side} height={side} fill="#FFFFFF" />
        <Path d={path} fill="#000000" />
      </Svg>
    </View>
  );
}

const styles = StyleSheet.create({
  code: { width: '100%', maxWidth: 320, aspectRatio: 1, alignSelf: 'center' },
});
