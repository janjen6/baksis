import { useRouter } from 'expo-router';
import { useState } from 'react';

import { Button } from '@/components/button';
import { Message } from '@/components/message';
import { Screen } from '@/components/screen';
import { TextField } from '@/components/text-field';
import { useSubmit } from '@/components/use-submit';
import { useChangeName, useProfile } from '@/session/use-profile';

export default function EditNameScreen() {
  const router = useRouter();
  const profile = useProfile();
  const changeName = useChangeName();
  // Empty until the user types, so a profile that loads late still fills the field.
  const [typedName, setTypedName] = useState<string>();
  const name = typedName ?? profile.data?.displayName ?? '';

  const { submit, busy, message, fieldErrors } = useSubmit(async () => {
    await changeName(name.trim());
    router.dismissTo('/profile');
  });

  return (
    <Screen>
      <Message text={message} tone="error" />
      <TextField
        label="Display name"
        hint="People see this name when they tip you."
        value={name}
        onChangeText={setTypedName}
        error={fieldErrors.displayName}
        autoComplete="name"
        onSubmitEditing={submit}
      />
      <Button title="Save name" onPress={submit} busy={busy} />
    </Screen>
  );
}
