import type { Capability } from '@core/api/generated';

/**
 * Um registro de qualquer catálogo de referência comercial.
 *
 * Os cinco catálogos têm a mesma forma no backend; a diferença entre eles é quais campos
 * fazem sentido, não a estrutura. `code` e `sortOrder` são opcionais aqui porque categoria
 * não tem código e categoria não tem ordem — e um tipo que finge que tem obrigaria a
 * inventar valor na tela.
 */
export interface ReferenceCatalogItem {
  readonly id: string;
  readonly code?: string | null;
  readonly name: string;
  readonly description?: string | null;
  readonly sortOrder?: number | null;
  readonly isActive: boolean;
  readonly createdAt?: string;
  readonly updatedAt?: string | null;
}

export interface ReferenceCatalogUpsert {
  readonly code?: string;
  readonly name: string;
  readonly description: string | null;
  readonly sortOrder?: number;
}

export type ReferenceCatalogSlug =
  | 'commercial-sources'
  | 'opportunity-loss-reasons'
  | 'lead-disqualification-reasons'
  | 'opportunity-categories'
  | 'opportunity-stages';

/**
 * O que muda de um catálogo para o outro.
 *
 * Isto é uma tabela de diferenças, não uma abstração genérica: cada catálogo continua com
 * rota, tipo e serviço próprios. O que se compartilha é a tela — o administrador não
 * precisa reaprender a mesma lista cinco vezes só porque as tabelas nasceram em momentos
 * diferentes.
 */
export interface ReferenceCatalogDefinition {
  readonly slug: ReferenceCatalogSlug;

  /** Rótulo no seletor de catálogo. Curto: ele divide espaço com os outros quatro. */
  readonly tab: string;
  readonly title: string;
  readonly description: string;

  /** Singular, para mensagens: "Origem excluída", "Excluir esta origem?". */
  readonly singular: string;
  readonly article: 'a' | 'o';

  /** Código estável, que sobrevive a uma renomeação. Categoria e etapa não têm. */
  readonly hasCode: boolean;

  /** Ordem de exibição na lista. Categoria é ordenada por nome. */
  readonly hasSortOrder: boolean;

  /**
   * Só a etapa reordena por arrastar: a ordem dela é semântica — desenha o funil —, e não
   * apresentação.
   */
  readonly hasReorder: boolean;

  /** O que aponta para este catálogo, na língua do comercial. Vai na confirmação. */
  readonly usedBy: string;

  /** Para onde o registro inativo continua aparecendo. */
  readonly historyNote: string;
}

export const REFERENCE_CATALOG_READ: Capability = 'pipeline-config.read';
export const REFERENCE_CATALOG_WRITE: Capability = 'pipeline-config.write';
export const REFERENCE_CATALOG_DELETE: Capability = 'pipeline-config.delete';

export const REFERENCE_CATALOGS: readonly ReferenceCatalogDefinition[] = [
  {
    slug: 'commercial-sources',
    tab: 'Origens',
    title: 'Origens comerciais',
    description: 'De onde o negócio veio. Classifica o lead na entrada e alimenta o relatório por origem.',
    singular: 'origem',
    article: 'a',
    hasCode: true,
    hasSortOrder: true,
    hasReorder: false,
    usedBy: 'leads',
    historyNote: 'Origem inativa continua explicando de onde vieram os leads antigos.',
  },
  {
    slug: 'opportunity-loss-reasons',
    tab: 'Motivos de perda',
    title: 'Motivos de perda',
    description: 'Por que a oportunidade foi perdida. É a informação que o relatório de funil fechado procura.',
    singular: 'motivo',
    article: 'o',
    hasCode: true,
    hasSortOrder: true,
    hasReorder: false,
    usedBy: 'oportunidades perdidas',
    historyNote: 'Motivo inativo continua explicando as perdas já registradas.',
  },
  {
    slug: 'lead-disqualification-reasons',
    tab: 'Motivos de desqualificação',
    title: 'Motivos de desqualificação',
    description: 'Por que o lead não seguiu para o funil. Mede o que chega e não qualifica.',
    singular: 'motivo',
    article: 'o',
    hasCode: true,
    hasSortOrder: true,
    hasReorder: false,
    usedBy: 'leads desqualificados',
    historyNote: 'Motivo inativo continua explicando as desqualificações já registradas.',
  },
  {
    slug: 'opportunity-categories',
    tab: 'Categorias',
    title: 'Categorias de oportunidade',
    description: 'Como o negócio é classificado no funil.',
    singular: 'categoria',
    article: 'a',
    hasCode: false,
    hasSortOrder: false,
    hasReorder: false,
    usedBy: 'oportunidades',
    historyNote: 'Categoria inativa continua classificando as oportunidades já fechadas.',
  },
  {
    slug: 'opportunity-stages',
    tab: 'Etapas do funil',
    title: 'Etapas do funil',
    description: 'As colunas do pipeline, na ordem em que o negócio avança.',
    singular: 'etapa',
    article: 'a',
    hasCode: false,
    hasSortOrder: true,
    hasReorder: true,
    usedBy: 'oportunidades e histórico de movimentação',
    historyNote: 'Etapa inativa continua aparecendo no histórico de movimentação do funil.',
  },
];

export function catalogBySlug(slug: string | null | undefined): ReferenceCatalogDefinition | null {
  return REFERENCE_CATALOGS.find((catalog) => catalog.slug === slug) ?? null;
}

/**
 * Ordena como o backend ordena: ordem de exibição primeiro, nome como desempate.
 *
 * Sem o segundo critério, dois registros com a mesma ordem trocariam de lugar entre
 * recargas e a lista pareceria instável sem nada ter mudado.
 */
export function orderCatalogItems(
  items: readonly ReferenceCatalogItem[],
): readonly ReferenceCatalogItem[] {
  return [...items].sort((first, second) => {
    const byOrder = (first.sortOrder ?? 0) - (second.sortOrder ?? 0);
    return byOrder === 0 ? first.name.localeCompare(second.name, 'pt-BR') : byOrder;
  });
}
