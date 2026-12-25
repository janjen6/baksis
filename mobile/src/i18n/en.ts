/** Every text of the app. The other languages must have the same keys, and TypeScript checks that. */
export const en = {
  tagline: 'Tips by QR code, without cash.',
  createAccount: 'Create account',
  signIn: 'Sign in',
  signOut: 'Sign out',
  home: 'Home',
  profile: 'Profile',

  displayName: 'Display name',
  displayNameHint: 'People see this name when they tip you.',
  email: 'Email',
  password: 'Password',
  passwordHint: 'At least 10 characters.',
  code: 'Code',

  confirmEmail: 'Confirm email',
  codeSent: 'We sent a code to {{email}}. It works for 30 minutes.',
  sendNewCode: 'Send a new code',
  newCodeSent: 'A new code is on its way. You can ask for one once a minute.',
  emailConfirmed: 'Your email is confirmed. Sign in to continue.',

  forgotPassword: 'Forgot password',
  forgotPasswordLink: 'Forgot password?',
  forgotPasswordIntro: 'Enter the email of your account. We will send you a code for a new password.',
  sendCode: 'Send code',
  newPassword: 'New password',
  // "If", because the API does not say whether the email has an account.
  resetCodeSent: 'If {{email}} has an account, a code is on its way. It works for 30 minutes.',
  newPasswordHint: 'At least 10 characters. You will be signed out on all devices.',
  changePassword: 'Change password',
  passwordChanged: 'Your password is changed. Sign in with the new one.',

  greeting: 'Hi',
  greetingWithName: 'Hi, {{name}}',
  scanQr: 'Scan QR',
  myQr: 'My QR',
  scanLater: 'Scanning comes with the next version of the app.',
  myQrPicture: 'Your personal QR code',
  myQrHint: 'Let the person who wants to tip you scan this. It always stays the same.',
  loadingQr: 'Loading your QR code',
  recentTips: 'Recent tips',
  noTips: 'No tips yet. The ones you give and receive will show here.',

  language: 'Language',
  loadingProfile: 'Loading your profile',
  tryAgain: 'Try again',
  editName: 'Edit name',
  saveName: 'Save name',
  deleteAccount: 'Delete account',
  deleteAccountWarning: 'This deletes your account, your name and your email for good. It cannot be undone.',
  deleteAccountPasswordHint: 'Enter it to confirm that it is you.',
  deleteMyAccount: 'Delete my account',

  checkFields: 'Check the marked fields.',
  noConnection: 'Could not reach the server. Check your connection and try again.',
  somethingWrong: 'Something went wrong. Try again.',
};

export type Texts = Record<keyof typeof en, string>;
