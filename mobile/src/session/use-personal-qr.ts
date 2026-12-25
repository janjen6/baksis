import { useQuery } from '@tanstack/react-query';

import { session } from './index';

type PersonalQr = { link: string };

/** The link that the personal QR of the signed-in user contains. */
export function usePersonalQr() {
  return useQuery({ queryKey: ['personalQr'], queryFn: () => session.request<PersonalQr>('/users/me/qr') });
}
