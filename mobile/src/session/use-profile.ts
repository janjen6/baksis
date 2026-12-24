import { useQuery } from '@tanstack/react-query';

import type { UserProfile } from '@/api/accounts';

import { session } from './index';

/** The signed-in user. Every screen that calls this shares one answer from the API. */
export function useProfile() {
  return useQuery({ queryKey: ['profile'], queryFn: () => session.request<UserProfile>('/users/me') });
}
