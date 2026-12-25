import { request } from './request';

export type TipRecipient = { displayName: string; canReceiveTips: boolean };

/** Reads the code from the text of a scanned QR. Any other QR, such as a menu or a Wi-Fi password, gives undefined. */
export const parseTipLink = (text: string) => /^baksis:\/\/t\/([1-9A-Za-z]{8})$/.exec(text)?.[1];

export const findRecipient = (code: string) => request<TipRecipient>(`/tip-codes/${encodeURIComponent(code)}`);
