import { useQuery } from '@tanstack/react-query';

import { session } from './index';

/** `Pending` means that Stripe still needs something from the user, or is checking it. */
type ReceiverStatus = 'NotStarted' | 'Pending' | 'Active';

/** Tells whether the signed-in user can receive tips. */
export function useReceiver() {
  return useQuery({
    queryKey: ['receiver'],
    queryFn: () => session.request<{ status: ReceiverStatus }>('/receiver'),
    // Stripe can finish its checks at any time, so ask again on every visit.
    staleTime: 0,
  });
}

/** The address of Stripe's form. It works once, so ask for a new one each time. */
export async function createOnboardingLink() {
  const { url } = await session.request<{ url: string }>('/receiver/onboarding', { method: 'POST' });
  return url;
}
