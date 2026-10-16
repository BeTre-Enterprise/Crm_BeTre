export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5230',
  publicLeadCapture: {
    officialSiteUrl: 'https://www.betre.com.br',
    captchaSiteKey: '',
    testCaptchaToken: '',
    consentVersion: 'local-helper',
  },
} as const;
