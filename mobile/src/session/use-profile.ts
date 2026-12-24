import { useQuery, useQueryClient } from '@tanstack/react-query';

import type { UserProfile } from '@/api/accounts';

import { session } from './index';

const profileKey = ['profile'];

/** The signed-in user. Every screen that calls this shares one answer from the API. */
export function useProfile() {
  return useQuery({ queryKey: profileKey, queryFn: () => session.request<UserProfile>('/users/me') });
}

export function useChangeName() {
  const queryClient = useQueryClient();
  return async (displayName: string) => {
    const profile = await session.request<UserProfile>('/users/me', { method: 'PATCH', body: { displayName } });
    // The answer is the new profile, so every screen can show it without asking the API again.
    queryClient.setQueryData(profileKey, profile);
  };
}
