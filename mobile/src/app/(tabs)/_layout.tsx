import { Tabs } from 'expo-router/js-tabs';
import { SymbolView, type SymbolViewProps } from 'expo-symbols';

const icon = (name: SymbolViewProps['name']) =>
  function TabIcon({ color, size }: { color: SymbolViewProps['tintColor']; size: number }) {
    return <SymbolView name={name} tintColor={color} size={size} />;
  };

const homeIcon = icon({ ios: 'house.fill', android: 'home', web: 'home' });
const profileIcon = icon({ ios: 'person.fill', android: 'person', web: 'person' });

export default function TabsLayout() {
  return (
    <Tabs screenOptions={{ headerShadowVisible: false }}>
      <Tabs.Screen name="index" options={{ title: 'Home', tabBarIcon: homeIcon }} />
      <Tabs.Screen name="profile" options={{ title: 'Profile', tabBarIcon: profileIcon }} />
    </Tabs>
  );
}
