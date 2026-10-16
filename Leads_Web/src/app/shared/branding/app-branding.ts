import { BRAND_ASSETS } from './brand-assets';

/**
 * Os fatos de identidade do produto, num lugar só.
 *
 * Não é white-label e não conhece organização: é o oposto disso. Nome, endereços
 * institucionais e contato comercial estavam espalhados por telas, títulos de rota e textos
 * de apoio, cada um repetindo a mesma string. Trocar o endereço do site significava procurar
 * por "betre.com.br" e torcer para achar todos.
 *
 * Os valores continuam sendo os da BeTre, fixos no código. O que muda é que passam a ter um
 * dono. No dia em que alguma parte disto vier da API — se vier —, é este objeto que ganha uma
 * origem, e nenhuma tela precisa saber.
 */
export const APP_BRANDING = {
  /** Nome do produto, como aparece para quem usa. */
  productName: 'Crm_BeTre',
  /** Nome da empresa dona do produto. */
  companyName: 'BeTre',
  /** Site institucional. */
  siteUrl: 'https://www.betre.com.br',
  /** Endereço onde o CRM responde em produção. */
  appUrl: 'https://crm.betre.com.br',
  /** Contato comercial oferecido a quem não tem acesso. */
  commercialEmail: 'comercial@betre.com.br',
  assets: BRAND_ASSETS,
} as const;

/**
 * Título de aba de uma tela interna. Eram 73 rotas repetindo `- Crm_BeTre` à mão.
 */
export function pageTitle(page: string): string {
  return `${page} - ${APP_BRANDING.productName}`;
}

/**
 * Título de uma tela pública — proposta compartilhada, formulário de captação.
 *
 * Assina com o nome da **empresa**, não o do produto: quem abre é o cliente, e o nome do CRM
 * que a BeTre usa por dentro não diz nada a ele. A diferença existia e estava certa; só não
 * estava escrita em lugar nenhum, o que a deixava a um "padroniza isso" de distância de ser
 * desfeita.
 */
export function publicPageTitle(page: string): string {
  return `${page} - ${APP_BRANDING.companyName}`;
}
