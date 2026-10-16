export const environment = {
  production: true,
  apiBaseUrl: 'https://api-crm.betre.com.br',
  publicLeadCapture: {
    officialSiteUrl: 'https://www.betre.com.br',
    captchaSiteKey: '',
    testCaptchaToken: '',
    consentVersion: 'betre-site-current',
  },
} as const;
