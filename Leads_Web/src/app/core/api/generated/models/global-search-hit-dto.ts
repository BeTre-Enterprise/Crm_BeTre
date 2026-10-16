/* eslint-disable */

import { GlobalSearchEntityType } from '../models/global-search-entity-type';
import { GlobalSearchMatchDto } from '../models/global-search-match-dto';
export interface GlobalSearchHitDto {

  /**
   * Para onde ir ao escolher o resultado. A rota vem da API porque e ela que sabe o
   * tipo; deixar a tela montar o caminho faria cada consumidor repetir o mapa de rotas.
   */
  actionUrl: string;
  entityType: GlobalSearchEntityType;
  id: string;
  matches: Array<GlobalSearchMatchDto>;
  score: number;
  subtitle?: string | null;
  title: string;
}
