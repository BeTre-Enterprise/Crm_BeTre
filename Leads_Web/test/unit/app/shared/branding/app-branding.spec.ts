import { APP_BRANDING, pageTitle, publicPageTitle } from '@shared/branding/app-branding';

describe('APP_BRANDING', () => {
  it('titles internal pages with the product name', () => {
    expect(pageTitle('Leads')).toBe('Leads - Crm_BeTre');
  });

  it('titles public pages with the company name, not the product', () => {



    expect(publicPageTitle('Proposta comercial')).toBe('Proposta comercial - BeTre');
  });

  it('keeps the BeTre defaults', () => {

    expect(APP_BRANDING.productName).toBe('Crm_BeTre');
    expect(APP_BRANDING.companyName).toBe('BeTre');
    expect(APP_BRANDING.siteUrl).toBe('https://www.betre.com.br');
    expect(APP_BRANDING.commercialEmail).toBe('comercial@betre.com.br');
  });

  it('exposes the brand assets through the same door', () => {
    expect(APP_BRANDING.assets.logo).toContain('betre-logo');
  });
});
