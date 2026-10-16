import type { GlobalSearchEntityType } from '@core/api/generated';

/**
 * Como cada tipo se chama e se desenha na paleta.
 *
 * O mapa é completo por construção: `Record<GlobalSearchEntityType, …>` faz o compilador
 * recusar a compilação no dia em que a API acrescentar um tipo, em vez de a tela cair num
 * `default` silencioso e mostrar um resultado sem nome.
 *
 * A **rota não está aqui.** Ela vem em `actionUrl`, da API. Este mapa já teve rotas, e três
 * delas apontavam para caminhos que o roteador não tem — `/app/admin/users/{id}` e
 * `/app/reference-catalogs/opportunity-stages/{id}` levavam a 404, o que parece registro
 * apagado.
 */
export const ENTITY_TYPE_LABELS: Record<GlobalSearchEntityType, string> = {
  Lead: 'Leads',
  Company: 'Empresas',
  Contact: 'Contatos',
  Opportunity: 'Oportunidades',
  Estimate: 'Estimativas',
  Proposal: 'Propostas',
  User: 'Usuários',
  ServiceCatalogItem: 'Catálogo de serviços',
  LaborRole: 'Papéis de trabalho',
  RateCard: 'Tabela de preços',
  PricingTemplate: 'Templates de precificação',
  OpportunityStage: 'Etapas do funil',
  OpportunityCategory: 'Categorias',
};

/** Duas letras, para o quadradinho à esquerda do resultado. */
export const ENTITY_TYPE_BADGES: Record<GlobalSearchEntityType, string> = {
  Lead: 'LE',
  Company: 'EM',
  Contact: 'CO',
  Opportunity: 'OP',
  Estimate: 'ES',
  Proposal: 'PR',
  User: 'US',
  ServiceCatalogItem: 'SV',
  LaborRole: 'PA',
  RateCard: 'R$',
  PricingTemplate: 'TP',
  OpportunityStage: 'ET',
  OpportunityCategory: 'CA',
};
